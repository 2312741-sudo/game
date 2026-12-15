using System;
using TramChanh.Core;
using TramChanh.Interaction;
using TramChanh.Orders;
using UnityEngine;

namespace TramChanh.Cakes
{
    public sealed class CakeItem : MonoBehaviour, IHoldable, IPreparedItem, IPreparationFeedback, IHeldItemAction
    {
        [SerializeField] private Transform _handGrip;
        [SerializeField] private GameObject _flatVisual;
        [SerializeField] private GameObject _rolledVisual;
        [SerializeField] private GameObject _paperVisual;
        private IDisposable _readySubscription, _deliverySubscription;
        private CakePreparation _preparation;
        public CakePreparation Preparation => _preparation;
        public Transform HandGrip => _handGrip;
        public ItemKind Kind => ItemKind.Cake;
        public OrderItemRef BoundItem => _preparation?.BoundItem ?? default;
        public bool IsFinished => _preparation != null && _preparation.IsFinished;
        public int Quality => _preparation?.Quality ?? 0;
        public string PreparationStateKey => _preparation?.PreparationStateKey ?? "cake.state.waiting";
        public string NextActionKey => _preparation?.NextActionKey ?? "cake.fill";
        public void Initialize(CakePreparation preparation, IEventBus events)
        {
            _preparation = preparation ?? throw new ArgumentNullException(nameof(preparation));
            _readySubscription?.Dispose(); _deliverySubscription?.Dispose();
            _readySubscription = events.Subscribe<OrderItemStatusChanged>(message =>
            {
                if (message.Item.PreparationId == _preparation.PreparationId) { Apply(); }
            });
            OrderId order = preparation.BoundItem.OrderId;
            _deliverySubscription = events.Subscribe<OrderStatusChanged>(message =>
            {
                if (message.OrderId == order && message.Status == OrderStatus.Delivered) { _preparation.Delivered(); Apply(); }
            });
            Apply();
        }
        public Result MarkReady() => _preparation.MarkReady();
        public void OnPickedUp(IHeldItemSlot hands)
        {
            if (!ReferenceEquals(hands.Current, this) || (_preparation.State != CakeState.Wrapped && _preparation.State != CakeState.Ruined))
            { throw new InvalidOperationException("Only wrapped or removed burnt cake enters hands."); }
        }
        public void OnReleased() { }
        // Discard (DEC-006): a burnt cake, or a wrapped cake whose order failed while it was in hands
        // (unbound, so Ready rejects it with ready.no_order and it would otherwise block the hands forever).
        public InteractionQuery QueryUse(InteractionContext context)
        {
            if (!ReferenceEquals(context.Hands.Current, this) || _preparation == null) { return new InteractionQuery(Availability.Hidden, "cake.discard_burnt"); }
            if (_preparation.State == CakeState.Ruined) { return new InteractionQuery(CakeStation.GuardActor(context), "cake.discard_burnt"); }
            bool orphaned = _preparation.State == CakeState.Wrapped && !_preparation.BoundItem.IsValid;
            return new InteractionQuery(orphaned ? CakeStation.GuardActor(context) : Availability.Hidden, "cake.discard_orphan");
        }
        public void ExecuteUse(InteractionContext context)
        {
            if (!QueryUse(context).Availability.IsAvailable) { return; }
            ItemDiscardHook.Raise(gameObject);
            context.Hands.TryRelease(); Destroy(gameObject);
        }
        public void Apply()
        {
            bool rolled = _preparation.State >= CakeState.Rolled && _preparation.State != CakeState.Ruined;
            if (_flatVisual != null) { _flatVisual.SetActive(!rolled); }
            if (_rolledVisual != null) { _rolledVisual.SetActive(rolled); PoseRolled(_preparation.State == CakeState.Rolled); }
            if (_paperVisual != null) { _paperVisual.SetActive(_preparation.State >= CakeState.Wrapped && _preparation.State != CakeState.Ruined); }
            if (_flatVisual != null)
            {
                float cooked = Mathf.Clamp01((float)(_preparation.Doneness / _preparation.Recipe.BurnThreshold));
                var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", Color.Lerp(new Color(1f, .85f, .45f), new Color(.12f, .06f, .02f), cooked));
                foreach (var renderer in _flatVisual.GetComponentsInChildren<Renderer>()) { renderer.SetPropertyBlock(block); }
            }
        }
        private bool _rolledRestKnown;
        private Vector3 _rolledRestPosition;
        private Quaternion _rolledRestRotation;
        /// <summary>While the roll waits on the grill plate it lies on its side; wrapped and handed over it stands up.</summary>
        private void PoseRolled(bool lying)
        {
            Transform roll = _rolledVisual.transform;
            if (!_rolledRestKnown) { _rolledRestPosition = roll.localPosition; _rolledRestRotation = roll.localRotation; _rolledRestKnown = true; }
            if (lying)
            {
                roll.localRotation = Quaternion.Euler(0f, 0f, 90f) * _rolledRestRotation;
                roll.localPosition = new Vector3(_rolledRestPosition.x, roll.localScale.x * 0.5f, _rolledRestPosition.z);
            }
            else { roll.localRotation = _rolledRestRotation; roll.localPosition = _rolledRestPosition; }
        }
        private void OnDestroy() { _readySubscription?.Dispose(); _deliverySubscription?.Dispose(); }
    }
}
