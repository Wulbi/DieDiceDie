using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>One sticker in the sticker list (Resources/UI/Elements/StickerSheetRow).</summary>
    public sealed class StickerSheetRow : MonoBehaviour
    {
        [SerializeField] Image art;
        [SerializeField] TMP_Text nameLabel;
        [SerializeField] TMP_Text effectLabel;
        [SerializeField] TMP_Text copiesLabel;

        public void Show(Sprite sprite, string stickerName, string effect, string copies)
        {
            art.sprite = sprite;
            art.enabled = sprite != null;
            nameLabel.text = stickerName;
            effectLabel.text = effect;
            copiesLabel.text = copies;
        }
    }
}
