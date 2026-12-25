using System.Collections.Generic;
using UnityEngine;
using TowerDefence.Core;
using TowerDefence.Data;

namespace TowerDefence.Combat
{
    /// <summary>
    /// Wave bosses call a few units of their own side. Player-placed bosses never get this.
    /// </summary>
    public class BossSummoner : MonoBehaviour
    {
        Unit boss;
        UnitData summonData;
        float interval;
        int count;
        int cap;
        float timer;
        readonly List<Unit> summoned = new List<Unit>();

        public static void AttachWaveBoss(Unit unit)
        {
            if (unit == null || unit.GetComponent<BossSummoner>() != null)
                return;
            if (!TryResolve(unit, out UnitData summon, out float every, out int batch, out int limit))
                return;

            BossSummoner summoner = unit.gameObject.AddComponent<BossSummoner>();
            summoner.boss = unit;
            summoner.summonData = summon;
            summoner.interval = every;
            summoner.count = batch;
            summoner.cap = limit;
        }

        static bool TryResolve(Unit unit, out UnitData summon, out float every, out int batch, out int limit)
        {
            summon = null;
            every = 0f;
            batch = 0;
            limit = 0;
            if (unit == null)
                return false;

            UnitData self = unit.GetData();
            if (self == null)
                return false;

            UnitData data = self;
            if (!HasSummon(data) && self.enemyCounterpart != null && HasSummon(self.enemyCounterpart))
                data = self.enemyCounterpart;
            if (!HasSummon(data))
                return false;

            summon = data.summonUnit;
            if (summon != null && summon.side != self.side && summon.enemyCounterpart != null)
                summon = summon.enemyCounterpart;
            if (summon == null || summon.prefab == null || summon.side != self.side)
                return false;

            every = data.summonInterval;
            batch = data.summonCount;
            limit = data.summonCap;
            return every > 0f && batch > 0 && limit > 0;
        }

        static bool HasSummon(UnitData data)
        {
            return data != null && data.summonUnit != null && data.summonInterval > 0f && data.summonCount > 0 && data.summonCap > 0;
        }

        void Update()
        {
            if (boss == null || boss.IsDead)
            {
                enabled = false;
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.HasMatchEnded())
                return;
            if (PhaseManager.Instance != null && PhaseManager.Instance.GetCurrentPhase() != GamePhase.Combat)
                return;
            if (TutorialDirector.Instance != null && TutorialDirector.Instance.HoldsUnitMarch())
                return;

            timer += Time.deltaTime;
            if (timer < interval)
                return;
            timer = 0f;
            Summon();
        }

        void Summon()
        {
            Prune();
            int room = cap - summoned.Count;
            int batch = Mathf.Min(count, room);
            if (batch <= 0)
                return;

            Spawner host = null;
            for (int i = 0; i < Spawner.AllSpawners.Count; i++)
            {
                Spawner candidate = Spawner.AllSpawners[i];
                if (candidate != null && !candidate.isPlayerSpawner)
                {
                    host = candidate;
                    break;
                }
            }
            if (host == null || boss.CurrentPath == null)
                return;

            Vector3 back = BackDirection();
            float rear = RearDistance(back);
            const float spacing = 1.05f;
            for (int i = 0; i < batch; i++)
            {
                Vector3 pos = boss.transform.position + back * (rear + spacing * (i + 1));
                pos.y = boss.transform.position.y;
                Unit spawned = host.ManualSpawnAtPosition(
                    summonData,
                    pos,
                    boss.CurrentPath,
                    boss.GetCurrentWaypointIndex(),
                    boss.WalksPathBackward);
                if (spawned != null)
                    summoned.Add(spawned);
            }
        }

        Vector3 BackDirection()
        {
            var points = boss.CurrentPath.GetPathPoints();
            int behind = boss.WalksPathBackward
                ? boss.GetCurrentWaypointIndex() + 1
                : boss.GetCurrentWaypointIndex() - 1;
            Vector3 back = Vector3.zero;
            if (points != null && behind >= 0 && behind < points.Count)
                back = points[behind] - boss.transform.position;
            if (back.sqrMagnitude < 0.0001f && points != null)
            {
                int current = boss.GetCurrentWaypointIndex();
                if (current >= 0 && current < points.Count)
                    back = boss.transform.position - points[current];
            }
            back.y = 0f;
            if (back.sqrMagnitude < 0.0001f)
                back = -boss.transform.forward;
            back.y = 0f;
            if (back.sqrMagnitude < 0.0001f)
                back = Vector3.back;
            return back.normalized;
        }

        float RearDistance(Vector3 back)
        {
            float rear = 0f;
            Vector3 origin = boss.transform.position;
            for (int i = 0; i < summoned.Count; i++)
            {
                Unit unit = summoned[i];
                if (unit == null || unit.IsDead) continue;
                Vector3 delta = unit.transform.position - origin;
                delta.y = 0f;
                float along = Vector3.Dot(delta, back);
                if (along > rear) rear = along;
            }
            return rear;
        }

        void Prune()
        {
            for (int i = summoned.Count - 1; i >= 0; i--)
            {
                if (summoned[i] == null || summoned[i].IsDead)
                    summoned.RemoveAt(i);
            }
        }
    }
}
