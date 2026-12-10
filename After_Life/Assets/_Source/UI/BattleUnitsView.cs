using System;
using System.Collections.Generic;
using System.Linq;
using Battle;
using UnityEngine;
using Zenject;

namespace UI
{
    public class BattleUnitsView : MonoBehaviour
    {
        [SerializeField] private Transform[] heroSlots;
        [SerializeField] private Transform[] enemySlots;

        private BattleController _controller;
        private BattleModel _displayedModel;
        private readonly Dictionary<BattleUnit, GameObject> _visuals = new Dictionary<BattleUnit, GameObject>();
        private readonly List<Transform> _extraEnemySlots = new List<Transform>();
        private bool _initialized;
        private bool _connected;

        [Inject]
        private void Init(BattleController controller)
        {
            _controller = controller;
        }

        private void Start()
        {
            _initialized = true;
            Connect();
        }

        private void OnEnable()
        {
            if (_initialized)
                Connect();
        }

        private void OnDisable()
        {
            if (!_connected)
                return;
            _controller.Changed -= Render;
            _connected = false;
        }

        private void Connect()
        {
            if (_connected)
                return;
            _controller.Changed += Render;
            _connected = true;
            if (_controller.Model != null)
                Render();
        }

        private void Render()
        {
            if (_displayedModel != _controller.Model)
            {
                foreach (var visual in _visuals.Values)
                {
                    visual.SetActive(false);
                    Destroy(visual);
                }
                _visuals.Clear();
                foreach (var slot in _extraEnemySlots) Destroy(slot.gameObject);
                _extraEnemySlots.Clear();
                _displayedModel = _controller.Model;
            }

            foreach (var unit in _visuals.Keys.Where(unit => !IsVisible(unit)).ToArray())
            {
                _visuals[unit].SetActive(false);
                Destroy(_visuals[unit]);
                _visuals.Remove(unit);
            }
            BuildParticipants();
        }

        private void BuildParticipants()
        {
            ValidateSlots(BattleTeam.Heroes, heroSlots);
            ValidateSlots(BattleTeam.Enemies, enemySlots);
            foreach (var unit in _controller.Model.Units.Where(unit => IsVisible(unit) && !_visuals.ContainsKey(unit)))
            {
                if (_controller.GetConfig(unit).VisualPrefab == null)
                    throw new InvalidOperationException($"Не назначена модель для {_controller.GetConfig(unit).DisplayName}.");
                var config = _controller.GetConfig(unit);
                var slots = unit.Team == BattleTeam.Heroes ? heroSlots : enemySlots.Concat(_extraEnemySlots).ToArray();
                var slot = slots.First(candidate => !_visuals.Values.Any(visual => visual.transform.parent == candidate));
                var visual = Instantiate(config.VisualPrefab, slot, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.name = _controller.GetUnitName(unit);
                _visuals.Add(unit, visual);
            }
            foreach (var pair in _visuals)
                pair.Value.name = _controller.GetUnitName(pair.Key);
        }

        private void ValidateSlots(BattleTeam team, Transform[] slots)
        {
            int count = _controller.Model.Units.Count(unit => unit.Team == team && IsVisible(unit));
            if (slots == null || slots.Length == 0 || slots.Any(slot => slot == null) || team == BattleTeam.Heroes && slots.Length < count)
                throw new InvalidOperationException($"Не хватает точек размещения для команды {team}.");
            if (team != BattleTeam.Enemies) return;
            while (slots.Length + _extraEnemySlots.Count < count)
            {
                int index = _extraEnemySlots.Count;
                var anchor = slots[slots.Length - 1];
                var slot = new GameObject($"EnemySlot{slots.Length + index + 1}").transform;
                slot.SetParent(anchor.parent, false);
                slot.localPosition = anchor.localPosition + new Vector3((index % 3 - 1) * 1.6f, 0, -(index / 3 + 1) * 1.8f);
                slot.localRotation = anchor.localRotation;
                _extraEnemySlots.Add(slot);
            }
        }

        private static bool IsVisible(BattleUnit unit) => unit.IsAlive && !unit.IsCaptured && !unit.IsOnBoat && !unit.IsStructure;
    }
}
