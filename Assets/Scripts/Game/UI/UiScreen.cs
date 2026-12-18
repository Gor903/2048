using System.Collections.Generic;
using UnityEngine;

namespace Tilevault.Game.UI
{
    // Built once then shown and hidden, so navigation costs no allocation or layout rebuild.
    public abstract class UiScreen : MonoBehaviour
    {
        public RectTransform Root { get; private set; }

        bool initialised;

        // Idempotent: Awake calls it at runtime, the capture pass calls it where Awake never fires.
        public void Initialise()
        {
            if (initialised) return;
            initialised = true;

            Root = (RectTransform)transform;
            UIFactory.Fill(Root);
            BuildContent();
        }

        void Awake() => Initialise();

        protected abstract void BuildContent();

        public bool Visible => gameObject.activeSelf;

        public virtual void Show()
        {
            gameObject.SetActive(true);
            OnShow();
        }

        public virtual void Hide()
        {
            OnHide();
            gameObject.SetActive(false);
        }

        protected virtual void OnShow() { }
        protected virtual void OnHide() { }

        public virtual void ApplyTheme() { }

        // True when the screen consumed the back button; false lets the stack pop.
        public virtual bool OnBack() => false;
    }

    // Nothing else shows or hides a screen, so the back button always has one story to follow.
    public sealed class ScreenStack
    {
        readonly List<UiScreen> stack = new List<UiScreen>();

        public UiScreen Current => stack.Count > 0 ? stack[stack.Count - 1] : null;
        public void Replace(UiScreen screen)
        {
            foreach (UiScreen s in stack) s.Hide();
            stack.Clear();
            stack.Add(screen);
            screen.Show();
        }

        public void Push(UiScreen screen)
        {
            Current?.Hide();
            stack.Add(screen);
            screen.Show();
        }

        public bool Pop()
        {
            if (stack.Count <= 1) return false;

            Current.Hide();
            stack.RemoveAt(stack.Count - 1);
            Current.Show();
            return true;
        }

        public void ApplyTheme()
        {
            foreach (UiScreen s in stack) s.ApplyTheme();
        }
    }
}
