using System;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VolcanoPrincessHelper
{
    internal sealed class WindowHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private HelperWindow window;
        private bool resize;
        internal void Init(HelperWindow owner, bool grip) { window = owner; resize = grip; }
        public void OnBeginDrag(PointerEventData e) => window.StartDrag();
        public void OnDrag(PointerEventData e) => window.Drag(e.delta, resize);
        public void OnEndDrag(PointerEventData e) => window.EndDrag(resize);
        public void OnPointerClick(PointerEventData e)
        {
            if (!resize && e.clickCount == 2 && !e.dragging) window.DoubleClick();
        }
    }

    internal sealed partial class HelperWindow
    {
        private int screenWidth, screenHeight;
        internal void DoubleClick() => Collapse();
        internal void StartDrag() { dragging = true; ShowTip(null); }
        internal void Drag(Vector2 delta, bool resize)
        {
            var pos = frame.anchoredPosition;
            pos.y = -pos.y;
            delta.y = -delta.y;
            delta /= canvas.scaleFactor;
            if (!resize) { Move(pos + delta); return; }
            size += delta;
            Layout();
            Move(pos);
        }
        internal void EndDrag(bool resize)
        {
            dragging = false;
            pointerFrame = Time.frameCount;
            SaveLayout();
            if (resize) Redraw();
        }

        internal void ShowTip(string tip)
        {
            if (tooltip) { UnityEngine.Object.Destroy(tooltip.gameObject); tooltip = null; }
            if (string.IsNullOrEmpty(tip) || modal || dragging) return;
            tooltip = UI.Box(root, "Hint", 0, 0, 380, 85);
            UI.Paint(tooltip, UI.Theme.Wood).raycastTarget = false;
            UI.Label(tooltip, tip, 12, 4, 356, 77, 17, true).color = HelperTheme.Cream;
            PositionTip();
        }

        private void PositionTip()
        {
            Vector2 mouse = Input.mousePosition / canvas.scaleFactor;
            tooltip.anchoredPosition = new Vector2(Mathf.Clamp(mouse.x + 12, 0, bounds.x - 380),
                Mathf.Clamp(mouse.y - bounds.y - 18, 85 - bounds.y, 0));
        }

        private void CloseModal()
        {
            if (!modal) return;
            pointerFrame = keyFrame = Time.frameCount;
            modal.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(modal.gameObject);
            modal = null;
        }

        internal void Confirm(string title, string body, Action yes)
        {
            CloseModal();
            ShowTip(null);
            if (OwnFocus && !EventSystem.current.alreadySelecting) EventSystem.current.SetSelectedGameObject(null);
            modal = UI.Box(root, "Confirm", 0, 0, bounds.x, bounds.y);
            UI.Paint(modal, null).color = new Color(.12f, .06f, .03f, .58f);
            var dialog = UI.Box(modal, "Confirmation", (bounds.x - 580) / 2, (bounds.y - 330) / 2, 580, 330);
            UI.Paint(dialog, UI.Theme.Frame);
            UI.Label(dialog, title, 18, 18, 544, 48, 25, true).fontStyle = FontStyle.Bold;
            UI.Label(dialog, body, 30, 70, 520, 172, 19, true);
            UI.Button(dialog, "Cancel", 96, 255, 180, 48, CloseModal);
            UI.Button(dialog, "Confirm", 304, 255, 180, 48, () => { CloseModal(); yes(); }, true);
        }

        private void CycleFocus()
        {
            var fields = frame.GetComponentsInChildren<InputField>();
            if (fields.Length == 0) return;
            int index = Array.FindIndex(fields, f => f.gameObject == Focus);
            bool back = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            var next = fields[(Math.Max(index, back ? 0 : -1) + (back ? -1 : 1) + fields.Length) % fields.Length];
            var scroll = next.GetComponentInParent<ScrollRect>();
            if (scroll && scroll.content.rect.height > scroll.viewport.rect.height)
            {
                scroll.StopMovement();
                float y = -scroll.content.InverseTransformPoint(next.transform.position).y;
                scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01((y - scroll.viewport.rect.height / 2 + 18) /
                    (scroll.content.rect.height - scroll.viewport.rect.height));
            }
            next.ActivateInputField();
        }

        internal void Update()
        {
            if (!Visible) return;
            if (BlockKeyboard) keyFrame = Time.frameCount;
            if (BlockPointer) pointerFrame = Time.frameCount;
            if (screenWidth != Screen.width || screenHeight != Screen.height || scale != Options.Scale.Value)
            {
                screenWidth = Screen.width;
                screenHeight = Screen.height;
                CloseModal();
                dragging = false;
                Redraw();
            }
            if (Rebinding && Input.anyKeyDown)
            {
                foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
                {
                    if (key >= KeyCode.Mouse0 || !Input.GetKeyDown(key)) continue;
                    if (key != KeyCode.Escape && key != KeyCode.Tab && key != KeyCode.Return && key != KeyCode.KeypadEnter)
                        Options.Toggle.Value = new KeyboardShortcut(key);
                    Rebinding = false;
                    Status("Panel shortcut: " + Options.Toggle.Value);
                    Redraw();
                    break;
                }
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (modal) CloseModal();
                else if (OwnFocus && Focus.GetComponent<InputField>()) EventSystem.current.SetSelectedGameObject(null);
                else { Toggle(); return; }
            }
            else if (!modal && !minimized)
            {
                if (Input.GetKeyDown(KeyCode.Tab)) CycleFocus();
                if (Search && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && Input.GetKeyDown(KeyCode.F))
                    Search.ActivateInputField();
            }
            if (redraw && !dragging && !modal) Draw();
            if (tooltip) PositionTip();
            if (!minimized && !modal && !dragging && Time.unscaledTime >= nextTick)
            {
                nextTick = Time.unscaledTime + .5f;
                Run(tabs[selected].Tick);
            }
        }

        public void Dispose()
        {
            if (canvas)
            {
                if (Visible) Toggle();
                UnityEngine.Object.Destroy(canvas.gameObject);
            }
            UI.Theme.Dispose();
        }
    }
}