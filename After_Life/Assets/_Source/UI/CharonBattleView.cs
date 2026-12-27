using System;
using System.Collections.Generic;
using System.Linq;
using Battle;
using UnityEngine;

namespace UI
{
    public class CharonBattleView : MonoBehaviour
    {
        [SerializeField] private GameObject markPrefab;
        [SerializeField] private GameObject vulnerabilityPrefab;
        [SerializeField] private Transform boatAnchor;

        private GameObject _mark;
        private GameObject _dome;
        private GameObject _vulnerability;
        private CharonBoatView _boat;

        public void Render(BattleController controller, IReadOnlyDictionary<BattleUnit, GameObject> visuals)
        {
            var boss = controller.Model.Units.FirstOrDefault(unit => controller.GetBehaviour(unit) is CharonBehaviour);
            if (boss == null || !boss.IsAlive || controller.Model.IsFinished)
            {
                Clear();
                return;
            }

            var behaviour = (CharonBehaviour)controller.GetBehaviour(boss);
            ShowAttached(ref _mark, markPrefab, behaviour.MarkedHero, visuals);
            ShowAttached(ref _dome, behaviour.Dome != null ? controller.GetConfig(behaviour.Dome).VisualPrefab : null,
                behaviour.Captive, visuals);
            bool vulnerable = behaviour.Phase == CharonPhase.SoulWindow || behaviour.Phase == CharonPhase.BoatWindow;
            ShowAttached(ref _vulnerability, vulnerabilityPrefab, vulnerable ? boss : null, visuals);

            bool sailing = behaviour.Phase == CharonPhase.Sailing && behaviour.Boat != null && behaviour.Boat.IsAlive;
            if (sailing)
            {
                if (_boat == null)
                {
                    var prefab = controller.GetConfig(behaviour.Boat).VisualPrefab;
                    _boat = Instantiate(prefab, boatAnchor, false).GetComponent<CharonBoatView>();
                    if (_boat == null) throw new InvalidOperationException("У лодки не настроен CharonBoatView.");
                }
                if (_boat.Capacity < behaviour.Passengers.Count)
                    throw new InvalidOperationException("В лодке не хватает мест для пассажиров.");
                for (int i = 0; i < behaviour.Passengers.Count; i++)
                {
                    if (!visuals.TryGetValue(behaviour.Passengers[i], out var visual)) continue;
                    visual.transform.SetParent(_boat.GetPassengerSlot(i), false);
                    visual.transform.localPosition = Vector3.zero;
                    visual.transform.localRotation = Quaternion.identity;
                }
            }
            else if (_boat != null)
            {
                Remove(_boat.gameObject);
                _boat = null;
            }
        }

        public void Clear()
        {
            Remove(_mark);
            Remove(_dome);
            Remove(_vulnerability);
            if (_boat != null) Remove(_boat.gameObject);
            _mark = null;
            _dome = null;
            _vulnerability = null;
            _boat = null;
        }

        private void OnDestroy() => Clear();

        private void ShowAttached(ref GameObject instance, GameObject prefab, BattleUnit unit,
            IReadOnlyDictionary<BattleUnit, GameObject> visuals)
        {
            if (unit == null || !unit.IsAlive || !visuals.TryGetValue(unit, out var visual))
            {
                Remove(instance);
                instance = null;
                return;
            }
            if (instance == null)
            {
                if (prefab == null) throw new InvalidOperationException("Не назначен префаб механики Харона.");
                instance = Instantiate(prefab, visual.transform, false);
            }
            else if (instance.transform.parent != visual.transform)
                instance.transform.SetParent(visual.transform, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
        }

        private void Remove(GameObject instance)
        {
            if (instance == null) return;
            instance.SetActive(false);
            Destroy(instance);
        }
    }
}
