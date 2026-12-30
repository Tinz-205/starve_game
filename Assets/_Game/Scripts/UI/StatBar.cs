using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Một thanh chỉ số. Nhấp nháy khi tới mức nguy hiểm.</summary>
    public sealed class StatBar : MonoBehaviour
    {
        [SerializeField] Image fill;
        [SerializeField] Image icon;
        [SerializeField] Text number;
        [SerializeField] float fullWidth = 210f;

        public void Show(float value, bool danger)
        {
            // Bề rộng nhảy theo bậc 3 đơn vị, bằng một pixel của hình, để thanh không bị nhòe.
            float width = Mathf.Round(fullWidth * value / 100f / 3f) * 3f;
            fill.rectTransform.sizeDelta = new Vector2(width, fill.rectTransform.sizeDelta.y);
            number.text = Mathf.CeilToInt(value).ToString();

            bool dim = danger && Time.unscaledTime % .6f < .3f;
            var color = dim ? new Color(1, 1, 1, .35f) : Color.white;
            icon.color = number.color = color;
            fill.canvasRenderer.SetAlpha(color.a);
        }
    }
}
