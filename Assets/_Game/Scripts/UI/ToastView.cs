using System.Collections.Generic;
using LucDiaMoi.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Các dòng thông báo ngắn phía trên ô đồ nhanh, tự mờ đi sau vài giây.</summary>
    public sealed class ToastView : MonoBehaviour
    {
        [Tooltip("Dòng đầu tiên nằm dưới cùng, là thông báo mới nhất.")]
        [SerializeField] Text[] lines;
        [SerializeField] float seconds = 3f;

        PlayerInventory inventory;
        readonly List<(string text, float until)> messages = new List<(string, float)>();

        void OnEnable()
        {
            inventory = GamePlayer.Local.Inventory;
            inventory.Message += Add;
        }

        void OnDisable() => inventory.Message -= Add;

        void Add(string text)
        {
            messages.RemoveAll(m => m.text == text); // cùng một câu thì chỉ hiện một lần
            messages.Insert(0, (text, Time.time + seconds + text.Length * .04f));
            if (messages.Count > lines.Length) messages.RemoveAt(lines.Length);
        }

        void Update()
        {
            messages.RemoveAll(m => m.until < Time.time);
            for (int i = 0; i < lines.Length; i++)
            {
                bool used = i < messages.Count;
                lines[i].enabled = used;
                if (!used) continue;
                lines[i].text = messages[i].text;
                lines[i].canvasRenderer.SetAlpha(Mathf.Clamp01((messages[i].until - Time.time) / .5f));
            }
        }
    }
}
