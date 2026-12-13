using UnityEngine;

namespace DieDiceDie.UI
{
    public enum StepState { Todo, Now, Done }

    /// <summary>Layout rules of the pencil shop's numbered steps (die → face → new number, slot → new hand).</summary>
    public static class PencilSteps
    {
        /// <summary>Number pencil blue, special-hand pencil red, face pencil green — in the order of the cards.</summary>
        public static readonly Color[] KindColors =
        {
            new Color32(0x2A, 0x5F, 0xB0, 255), new Color32(0xB3, 0x20, 0x2C, 255), new Color32(0x1F, 0x8A, 0x4C, 255),
        };

        /// <summary>The first <paramref name="filled"/> steps are done, the next one is the step to do now.</summary>
        public static StepState[] States(int stepCount, int filled)
        {
            var states = new StepState[Mathf.Max(0, stepCount)];
            filled = Mathf.Clamp(filled, 0, states.Length);
            for (int i = 0; i < states.Length; i++)
                states[i] = i < filled ? StepState.Done : i == filled ? StepState.Now : StepState.Todo;
            return states;
        }

        /// <summary>Tiles are 84 wide; more than eight in a step (D10, D12, D20) and they shrink to 56.</summary>
        public static float TileSize(int count) => count > 8 ? 56f : 84f;

        public static float TileGap(float tileSize) => tileSize > 56f ? 12f : 8f;

        public static int PerRow(float width, float tileSize, float gap)
            => Mathf.Max(1, Mathf.FloorToInt((width + gap) / (tileSize + gap)));

        public static int Rows(int count, int perRow) => count <= 0 ? 0 : (count + perRow - 1) / perRow;
    }
}
