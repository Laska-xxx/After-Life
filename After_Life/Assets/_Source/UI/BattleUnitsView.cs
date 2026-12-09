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
                BuildParticipants();

            foreach (var pair in _visuals)
                pair.Value.SetActive(pair.Key.IsAlive);
        }

        private void BuildParticipants()
        {
            ValidateSlots(BattleTeam.Heroes, heroSlots);
            ValidateSlots(BattleTeam.Enemies, enemySlots);
            foreach (var unit in _controller.Model.Units)
            {
                if (_controller.GetConfig(unit).VisualPrefab == null)
                    throw new InvalidOperationException($"Не назначена модель для {_controller.GetConfig(unit).DisplayName}.");
            }

            foreach (var visual in _visuals.Values)
            {
                visual.SetActive(false);
                Destroy(visual);
            }
            _visuals.Clear();

            int heroIndex = 0;
            int enemyIndex = 0;
            foreach (var unit in _controller.Model.Units)
            {
                var config = _controller.GetConfig(unit);
                var slot = unit.Team == BattleTeam.Heroes ? heroSlots[heroIndex++] : enemySlots[enemyIndex++];
                var visual = Instantiate(config.VisualPrefab, slot, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.name = config.DisplayName;
                _visuals.Add(unit, visual);
            }
            _displayedModel = _controller.Model;
        }

        private void ValidateSlots(BattleTeam team, Transform[] slots)
        {
            int count = _controller.Model.Units.Count(unit => unit.Team == team);
            if (slots == null || slots.Length < count || slots.Take(count).Any(slot => slot == null))
                throw new InvalidOperationException($"Не хватает точек размещения для команды {team}.");
        }
    }
}
