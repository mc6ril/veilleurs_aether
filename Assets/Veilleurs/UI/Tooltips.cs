using UnityEngine;
using UnityEngine.UIElements;

namespace Veilleurs.UI
{
    internal sealed class Tooltips
    {
        private const long Delay = 350;
        private const float Width = 300;
        private const float Margin = 18;

        private readonly VisualElement _root;
        private readonly Label _bubble = Build.Text(string.Empty, "infobulle");
        private VisualElement _target;
        private Vector2 _pointer;

        public Tooltips(VisualElement root)
        {
            _root = root;
            _bubble.pickingMode = PickingMode.Ignore;
            _bubble.style.display = DisplayStyle.None;
            root.Add(_bubble);
            root.RegisterCallback<PointerOverEvent>(Follow, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerDownEvent>(_ => Hide(), TrickleDown.TrickleDown);
        }

        public void Hide()
        {
            _target = null;
            _bubble.style.display = DisplayStyle.None;
        }

        public void Detach()
        {
            _root.UnregisterCallback<PointerOverEvent>(Follow, TrickleDown.TrickleDown);
        }

        private void Follow(PointerOverEvent moved)
        {
            _pointer = _root.WorldToLocal(moved.position);
            VisualElement target = moved.target as VisualElement;
            while (target != null && string.IsNullOrEmpty(target.tooltip))
            {
                target = target.parent;
            }

            if (target == _target)
            {
                return;
            }

            Hide();
            _target = target;
            if (target != null)
            {
                _bubble.schedule.Execute(() => Open(target)).ExecuteLater(Delay);
            }
        }

        private void Open(VisualElement target)
        {
            if (target != _target || target.panel == null)
            {
                return;
            }

            Vector2 size = _root.layout.size;
            bool isRight = _pointer.x > size.x - Width - Margin;
            bool isLow = _pointer.y > size.y * 0.7f;
            _bubble.text = target.tooltip;
            _bubble.style.left = isRight ? StyleKeyword.Auto : _pointer.x + Margin;
            _bubble.style.right = isRight ? size.x - _pointer.x + Margin : StyleKeyword.Auto;
            _bubble.style.top = isLow ? StyleKeyword.Auto : _pointer.y + Margin;
            _bubble.style.bottom = isLow ? size.y - _pointer.y + Margin : StyleKeyword.Auto;
            _bubble.style.display = DisplayStyle.Flex;
            _bubble.BringToFront();
        }
    }
}
