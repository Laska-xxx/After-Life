using UnityEngine;

namespace UI
{
    public class CharonBoatView : MonoBehaviour
    {
        [SerializeField] private Transform[] passengerSlots;

        public int Capacity => passengerSlots.Length;
        public Transform GetPassengerSlot(int index) => passengerSlots[index];
    }
}
