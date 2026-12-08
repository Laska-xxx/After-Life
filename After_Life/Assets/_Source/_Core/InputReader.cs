using System;
using UnityEngine;

namespace Core
{
    public class InputReader : IDisposable
    {
        public GameInput GameInput { get; private set; }
        public ActionMapType CurrentActionMapType { get; private set; }

        public InputReader()
        {
            GameInput = new GameInput();
            SwitchActionMapType(ActionMapType.Player);
            Application.quitting += Dispose;
        }

        private void DisableAllActionMaps()
        {
            GameInput?.Player.Disable();
            GameInput?.UI.Disable();
        }

        public void SwitchActionMapType(ActionMapType mapType)
        {
            DisableAllActionMaps();

            switch (mapType)
            {
                case ActionMapType.Player:
                    GameInput?.Player.Enable();
                    break;
                case ActionMapType.UI:
                    GameInput?.UI.Enable();
                    break;
            }

            CurrentActionMapType = mapType;
        }

        public void Dispose()
        {
            Application.quitting -= Dispose;
            GameInput?.Dispose();
            GameInput = null;
        }
    }

    public enum ActionMapType
    {
        Player,
        UI
    }
}
