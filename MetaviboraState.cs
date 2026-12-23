using System.Collections.Generic;
using AmongUs.GameOptions;
using UnityEngine;

namespace MetaviboraMod
{
    // Um corpo que esta sendo dissolvido pelo acido
    public class Dissolve
    {
        public byte PlayerId;
        public float Created;
        public bool Found;
        public float Start;
        public Vector3 BaseScale;
        public DeadBody Body;
    }

    public static class MetaviboraState
    {
        // true = voce (dono da sala) e a Metavibora nesta partida
        public static bool Active;
        static bool converted;

        // jogadores mortos pelo acido (o corpo deles nao pode ser reportado)
        public static readonly HashSet<byte> AcidVictims = new HashSet<byte>();
        static readonly List<Dissolve> pending = new List<Dissolve>();

        const float DissolveTime = 1.5f;
        static readonly Color AcidGreen = new Color(0.35f, 1f, 0.2f, 1f);

        public static void Reset()
        {
            Active = false;
            converted = false;
            AcidVictims.Clear();
            pending.Clear();
        }

        // chamado todo frame pelo HudManager.Update
        public static void Tick()
        {
            var me = PlayerControl.LocalPlayer;
            if (ShipStatus.Instance == null || me == null || me.Data == null)
            {
                if (converted || AcidVictims.Count > 0) Reset();
                return;
            }

            TryBecomeMetavibora(me);
            RunDissolves();
        }

        static void TryBecomeMetavibora(PlayerControl me)
        {
            if (converted) return;

            var client = AmongUsClient.Instance;
            if (client == null || !client.AmHost) return; // so funciona se voce for o dono da sala
            if (client.GameState != InnerNet.InnerNetClient.GameStates.Started) return;
            if (!me.moveable || MeetingHud.Instance != null || me.Data.IsDead) return;

            var role = me.Data.RoleType;
            if (role == RoleTypes.Impostor)
            {
                // Impostor comum nao tem botao de metamorfose: vira Shapeshifter (que tambem mata)
                me.RpcSetRole(RoleTypes.Shapeshifter, true);
            }
            else if (role != RoleTypes.Shapeshifter)
            {
                return; // tripulante ou outra funcao: nada a fazer
            }

            converted = true;
            Active = true;

            if (HudManager.Instance != null)
                HudManager.Instance.ShowPopUp("Voce e a METAVIBORA!\nMetamorfoseie em alguem e mate com acido.");
        }

        public static void AddAcid(byte playerId)
        {
            AcidVictims.Add(playerId);
            pending.Add(new Dissolve { PlayerId = playerId, Created = Time.time });
        }

        static void RunDissolves()
        {
            float now = Time.time;

            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var d = pending[i];

                if (!d.Found)
                {
                    // o corpo aparece um instante depois da animacao de matar
                    foreach (var b in UnityEngine.Object.FindObjectsOfType<DeadBody>())
                    {
                        if (b.ParentId == d.PlayerId)
                        {
                            d.Body = b;
                            d.Found = true;
                            d.Start = now;
                            d.BaseScale = b.transform.localScale;
                            break;
                        }
                    }

                    if (!d.Found)
                    {
                        if (now - d.Created > 4f)
                        {
                            // nao apareceu corpo (kill falhou): libera
                            AcidVictims.Remove(d.PlayerId);
                            pending.RemoveAt(i);
                        }
                        continue;
                    }
                }

                // o jogo ja removeu o corpo (ex.: comecou reuniao)
                if (d.Body == null)
                {
                    pending.RemoveAt(i);
                    continue;
                }

                float t = Mathf.Clamp01((now - d.Start) / DissolveTime);

                // fica verde e vai derretendo
                var tint = Color.Lerp(Color.white, AcidGreen, Mathf.Min(1f, t * 3f));
                foreach (var r in d.Body.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (r != null) r.color = tint;
                }

                d.Body.transform.localScale = new Vector3(
                    d.BaseScale.x * (1f - 0.3f * t),
                    d.BaseScale.y * (1f - t),
                    d.BaseScale.z);

                if (t >= 1f)
                {
                    UnityEngine.Object.Destroy(d.Body.gameObject);
                    pending.RemoveAt(i);
                }
            }
        }
    }
}
