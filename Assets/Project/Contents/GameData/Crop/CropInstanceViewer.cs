using CoreEngine.Pool;
using Farm.UI;
using UnityEngine;

namespace Farm.Crop
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class CropInstanceViewer : BaseObjectViewer<CropInstance>, IPoolable
    {
        private static readonly Color32 RottenColor = new(130, 70, 20, 255);

        private SpriteRenderer _spriteRenderer;

        public IPoolReleaser Releaser { get; set; }

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        protected override void OnConnected(CropInstance target)
        {
            target.OnStateChanged += HandleCropStateChanged;
        }

        protected override void OnDisconnected(CropInstance target)
        {
            target.OnStateChanged -= HandleCropStateChanged;
        }

        private void HandleCropStateChanged(CropInstance _)
        {
            UpdateView();
        }

        public override void UpdateView()
        {
            if (_spriteRenderer == null) return;

            if (!HasTarget)
            {
                ClearView();
                return;
            }

            _spriteRenderer.sprite = ConnectObject.GetCurrentSprite();
            _spriteRenderer.color = ConnectObject.IsRotten ? RottenColor : Color.white;
        }

        public override void ClearView()
        {
            if (_spriteRenderer == null) return;

            _spriteRenderer.sprite = null;
            _spriteRenderer.color = Color.white;
        }

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
            Disconnect();
        }
    }
}
