using UnityEngine;

namespace DieDiceDie.Dice
{
    public class DiceFixSlot : MonoBehaviour
    {
        public bool IsOccupied { get; private set; }
        public Die OccupyingDie { get; private set; }

        public void Occupy(Die die)
        {
            OccupyingDie = die;
            IsOccupied = true;
            gameObject.SetActive(false);
        }

        public void Release()
        {
            OccupyingDie = null;
            IsOccupied = false;
            gameObject.SetActive(true);
        }
    }
}
