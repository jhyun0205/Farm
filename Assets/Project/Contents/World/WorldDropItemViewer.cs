using CoreEngine.Pool;
using Farm.UI;
using UnityEngine;

namespace Farm.WorldItem
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class WorldDropItemViewer : BaseObjectViewer<WorldDropItemData>, IPoolable
    {
        private SpriteRenderer _spriteRenderer;

        public IPoolReleaser Releaser { get; set; }

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void SetWorldPosition(Vector2 worldPos)
        {
            transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
        }

        public void SetAlpha(float alpha)
        {
            if (_spriteRenderer == null) return;

            Color c = _spriteRenderer.color;
            c.a = Mathf.Clamp01(alpha);
            _spriteRenderer.color = c;
        }

        public override void UpdateView()
        {
            if (_spriteRenderer == null) return;

            if (!HasTarget || ConnectObject.Record == null)
            {
                ClearView();
                return;
            }

            // TODO: ItemRecord의 실제 스프라이트 조회 프로퍼티/메서드로 교체 (예: ConnectObject.Record.GetIcon())
            // _spriteRenderer.sprite = ConnectObject.Record.GetIcon();
            SetAlpha(1f);
        }

        public override void ClearView()
        {
            if (_spriteRenderer == null) return;

            _spriteRenderer.sprite = null;
            SetAlpha(1f);
        }

        public void OnSpawn()
        {
            SetAlpha(1f);
        }

        public void OnDespawn()
        {
            Disconnect();
        }
    }
}
