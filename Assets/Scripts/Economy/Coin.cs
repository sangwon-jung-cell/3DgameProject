using System.Collections.Generic;
using Allike.Core;
using UnityEngine;

namespace Allike.Economy
{
    /// <summary>
    /// 바닥에 떨어진 동전 하나. 튀어나와 바닥에 내려앉고 → 제자리에서 돌다가 → 플레이어가 가까이 오면 빨려 가서 지갑에 들어간다.
    /// 콜라이더가 없어 사격·이동 판정에 끼지 않는다. 줍기는 거리로만 잰다 (한 판에 동전이 많지 않다).
    /// </summary>
    [DisallowMultipleComponent]
    public class Coin : MonoBehaviour
    {
        private enum Phase
        {
            Popping,
            Resting,
            Attracting,

            /// <summary>스테이지를 깨서 이미 지갑에 넣었고, 날아가는 모습만 보여준다.</summary>
            Vacuuming
        }

        /// <summary>지금 씬에 있는 동전들. 스테이지를 깼을 때 한꺼번에 거둔다.</summary>
        private static readonly List<Coin> ActiveCoins = new List<Coin>();

        private CoinSettings settings;
        private Transform player;
        private Health playerHealth;
        private Phase phase;
        private Vector3 popStart;
        private Vector3 restPoint;
        private float phaseTime;
        private float speed;
        private bool isCredited;

        /// <summary>떨어뜨린 쪽(CoinDropper)이 생성 직후 부른다.</summary>
        public void Launch(CoinSettings coinSettings, Transform target, Vector3 start, Vector3 rest)
        {
            settings = coinSettings;
            player = target;
            playerHealth = target != null ? target.GetComponent<Health>() : null;
            popStart = start;
            restPoint = rest;
            phase = Phase.Popping;
            phaseTime = 0f;
            transform.position = start;
            transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        /// <summary>
        /// 바닥에 남은 동전을 모두 지금 지갑에 넣고, 플레이어에게 날아가는 모습만 보여준다.
        /// 스테이지를 깨면 몇 초 뒤 다음 씬으로 넘어가서, 직접 주우러 갈 시간이 없기 때문이다.
        /// </summary>
        public static void CollectAllRemaining()
        {
            // 거두는 도중 목록이 바뀌지 않도록 복사본을 돈다.
            foreach (Coin coin in ActiveCoins.ToArray())
            {
                if (coin != null) { coin.CreditAndVacuum(); }
            }
        }

        private void OnEnable() => ActiveCoins.Add(this);

        private void OnDisable() => ActiveCoins.Remove(this);

        private void Update()
        {
            if (settings == null) { return; }

            float deltaTime = Time.deltaTime;
            phaseTime += deltaTime;
            transform.Rotate(0f, settings.SpinSpeed * deltaTime, 0f, Space.World);

            switch (phase)
            {
                case Phase.Popping:
                    TickPop();
                    break;
                case Phase.Resting:
                    TickRest();
                    break;
                case Phase.Attracting:
                    FlyToPlayer(settings.AttractAcceleration, deltaTime);
                    break;
                case Phase.Vacuuming:
                    FlyToPlayer(settings.VacuumAcceleration, deltaTime);
                    break;
            }
        }

        /// <summary>죽은 자리에서 흩어질 곳까지 포물선으로 튄다. 튀는 동안은 빨려 가지 않는다.</summary>
        private void TickPop()
        {
            float t = Mathf.Clamp01(phaseTime / settings.PopDuration);
            Vector3 position = Vector3.Lerp(popStart, restPoint, t);
            position.y += settings.PopArcHeight * 4f * t * (1f - t);
            transform.position = position;

            if (t >= 1f) { EnterPhase(Phase.Resting); }
        }

        private void TickRest()
        {
            float bob = Mathf.Sin(phaseTime * settings.BobFrequency * 2f * Mathf.PI) * settings.BobAmplitude;
            transform.position = restPoint + Vector3.up * bob;

            if (player == null || IsPlayerDead) { return; }

            float radius = settings.AttractRadius;
            if ((CollectTarget - transform.position).sqrMagnitude <= radius * radius)
            {
                speed = settings.AttractStartSpeed;
                EnterPhase(Phase.Attracting);
            }
        }

        /// <summary>한 번 빨려 오기 시작하면 플레이어가 도망가도 끝까지 따라간다.</summary>
        private void FlyToPlayer(float acceleration, float deltaTime)
        {
            if (player == null)
            {
                // 플레이어가 없어졌으면(씬 전환 직전 등) 이미 넣은 동전만 정리한다.
                if (isCredited) { Destroy(gameObject); }
                return;
            }

            // 죽은 뒤엔 줍지 않는다 (죽으면 이번 스테이지 몫을 버리는데, 그 뒤에 또 들어오면 안 된다). 이미 넣은 건 날아가는 모습만 보여준다.
            if (!isCredited && IsPlayerDead) { return; }

            speed = Mathf.Min(settings.AttractMaxSpeed, speed + acceleration * deltaTime);

            Vector3 target = CollectTarget;
            transform.position = Vector3.MoveTowards(transform.position, target, speed * deltaTime);

            if ((target - transform.position).sqrMagnitude <= settings.CollectDistance * settings.CollectDistance)
            {
                Collect();
            }
        }

        private void CreditAndVacuum()
        {
            Credit();

            if (phase == Phase.Attracting || phase == Phase.Vacuuming) { phase = Phase.Vacuuming; return; }

            speed = settings != null ? settings.AttractStartSpeed : 0f;
            EnterPhase(Phase.Vacuuming);
        }

        private void Collect()
        {
            Credit();
            Destroy(gameObject);
        }

        /// <summary>한 동전은 한 번만 지갑에 들어간다 (거둔 뒤 날아와 닿을 때 또 넣지 않게).</summary>
        private void Credit()
        {
            if (isCredited) { return; }

            isCredited = true;
            Wallet.Add(settings != null ? settings.ValuePerCoin : 1);
        }

        private void EnterPhase(Phase next)
        {
            phase = next;
            phaseTime = 0f;
        }

        private bool IsPlayerDead => playerHealth != null && !playerHealth.IsAlive;

        private Vector3 CollectTarget => player.position + Vector3.up * settings.CollectTargetHeight;
    }
}
