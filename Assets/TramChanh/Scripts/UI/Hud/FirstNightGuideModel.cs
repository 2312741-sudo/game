using System;
using System.Collections.Generic;
using TramChanh.Core;
using TramChanh.Interaction;
using TramChanh.Orders;
using UnityEngine;

namespace TramChanh.UI.Hud
{
    /// <summary>
    /// Tracks the player's first order from arrival to payment and exposes plain-C# guide copy.
    /// Read-only observer over <see cref="IOrderService"/> and <see cref="IHeldItemSlot"/>.
    /// </summary>
    public sealed class FirstNightGuideModel : IDisposable
    {
        public const double CompletedHoldSeconds = 8d;

        private readonly IOrderService _orders;
        private readonly IHeldItemSlot _hands;
        private readonly Func<double> _now;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private bool _completedFirstOrder;
        private double _completedAt = -1d;
        private bool _disposed;

        public FirstNightGuideModel(IOrderService orders, IHeldItemSlot hands, IEventBus events, Func<double> now = null)
        {
            _orders = orders ?? throw new ArgumentNullException(nameof(orders));
            _hands = hands ?? throw new ArgumentNullException(nameof(hands));
            if (events == null) { throw new ArgumentNullException(nameof(events)); }
            _now = now ?? (() => Time.unscaledTimeAsDouble);

            _subscriptions.Add(events.Subscribe<OrderStatusChanged>(OnOrderStatusChanged));
            _subscriptions.Add(events.Subscribe<OrderItemStatusChanged>(_ => Refresh()));
            _subscriptions.Add(events.Subscribe<HeldItemChanged>(_ => Refresh()));
            Refresh();
        }

        public FirstNightStep Step { get; private set; } = FirstNightStep.TakeOrder;
        public string Badge { get; private set; } = string.Empty;
        public string Title { get; private set; } = string.Empty;
        public string Body { get; private set; } = string.Empty;
        public float ProgressFraction { get; private set; } = 0.2f;
        public bool IsVisible => Step != FirstNightStep.Hidden;
        public Exception LastFault { get; private set; }
        public event Action Changed;

        public void Tick()
        {
            if (_disposed || Step == FirstNightStep.Hidden) { return; }
            if (Step == FirstNightStep.Completed && _completedAt >= 0d && _now() - _completedAt >= CompletedHoldSeconds)
            {
                Dismiss();
                return;
            }
            Refresh();
        }

        public void Dismiss()
        {
            if (_disposed || Step == FirstNightStep.Hidden) { return; }
            Step = FirstNightStep.Hidden;
            Badge = string.Empty;
            Title = string.Empty;
            Body = string.Empty;
            ProgressFraction = 1f;
            Changed?.Invoke();
        }

        public void Refresh()
        {
            if (_disposed || Step == FirstNightStep.Hidden) { return; }

            FirstNightStep nextStep;
            string nextBadge;
            string nextTitle;
            string nextBody;
            float nextProgress;

            try
            {
                ComputeState(out nextStep, out nextBadge, out nextTitle, out nextBody, out nextProgress);
            }
            catch (Exception fault)
            {
                LastFault = fault;
                return;
            }

            if (nextStep == Step
                && string.Equals(nextBadge, Badge, StringComparison.Ordinal)
                && string.Equals(nextTitle, Title, StringComparison.Ordinal)
                && string.Equals(nextBody, Body, StringComparison.Ordinal)
                && Math.Abs(nextProgress - ProgressFraction) < 0.001f)
            {
                return;
            }

            Step = nextStep;
            Badge = nextBadge;
            Title = nextTitle;
            Body = nextBody;
            ProgressFraction = nextProgress;
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed) { return; }
            _disposed = true;
            foreach (IDisposable subscription in _subscriptions) { subscription.Dispose(); }
            _subscriptions.Clear();
        }

        private void OnOrderStatusChanged(OrderStatusChanged change)
        {
            if (change.Status == OrderStatus.Completed)
            {
                _completedFirstOrder = true;
                if (_completedAt < 0d) { _completedAt = _now(); }
            }
            Refresh();
        }

        private void ComputeState(out FirstNightStep step, out string badge, out string title, out string body, out float progress)
        {
            if (_completedFirstOrder)
            {
                if (_completedAt < 0d) { _completedAt = _now(); }
                step = FirstNightStep.Completed;
                badge = "HOÀN TẤT ĐƠN ĐẦU TIÊN";
                title = "Tuyệt vời! Bạn đã nắm nhịp quầy";
                body = "Tiền đã vào két và uy tín bắt đầu tăng. Hãy tiếp tục phục vụ khách mới trước 24:00 nhé! Bấm [H] bất cứ lúc nào để mở lại sổ tay.";
                progress = 1f;
                return;
            }

            IReadOnlyList<IReadOnlyOrder> active = _orders.Active ?? Array.Empty<IReadOnlyOrder>();

            IReadOnlyOrder pickedUpOrder = FindFirstWithStatus(active, OrderStatus.PickedUpByLobby)
                ?? FindFirstWithStatus(active, OrderStatus.Delivered);
            if (pickedUpOrder != null)
            {
                string destination = FormatOrigin(pickedUpOrder.Origin);
                step = FirstNightStep.DeliverOrder;
                badge = "HƯỚNG DẪN ĐƠN ĐẦU · BƯỚC 4/4";
                title = "Mang đơn ra giao cho " + destination;
                body = "Khách ngừng tụt kiên nhẫn khi bạn đang bưng món! Hãy đi tới " + destination + ", ngắm vào bàn/xe và bấm [E] để giao món & nhận tiền.";
                progress = 0.85f;
                return;
            }

            IReadOnlyOrder readyOrder = FindFirstWithStatus(active, OrderStatus.Ready);
            if (readyOrder != null)
            {
                step = FirstNightStep.PickUpReady;
                badge = "HƯỚNG DẪN ĐƠN ĐẦU · BƯỚC 3/4";
                title = "Bưng đơn trên Quầy giao";
                body = "Món đã sẵn sàng! Với hai tay trống, hãy ngắm vào Quầy giao ở giữa xe hàng và bấm [E] để nhấc trọn đơn lên.";
                progress = 0.70f;
                return;
            }

            IHoldable held = _hands.Current;
            if (held is UnityEngine.Object unityHeld && unityHeld == null) { held = null; }
            if (held is IPreparedItem prepared && prepared.IsFinished)
            {
                step = FirstNightStep.PlaceOnReady;
                badge = "HƯỚNG DẪN ĐƠN ĐẦU · BƯỚC 2/4";
                title = "Đặt món xong lên Quầy giao";
                body = "Món trên tay đã hoàn tất! Quay vào giữa quầy, ngắm vào Quầy giao (ô đặt món) và bấm [E] để đặt xuống.";
                progress = 0.55f;
                return;
            }

            IReadOnlyOrder prepOrder = FindFirstWithStatus(active, OrderStatus.InPreparation)
                ?? FindFirstWithStatus(active, OrderStatus.SentToStall);
            if (prepOrder != null)
            {
                ComputePrepNeeds(prepOrder, out bool needsDrink, out bool needsCake);
                step = FirstNightStep.PrepareItem;
                badge = "HƯỚNG DẪN ĐƠN ĐẦU · BƯỚC 2/4";
                if (needsDrink && needsCake)
                {
                    title = "Chế biến Trà & Bánh lăn cho đơn";
                    body = "Quay lại quầy: pha Trà bên phải (lấy túi [E] → mở [F] → thạch dừa [E] → thạch chanh [E] → đá [E] → giữ [F] lắc → lau [E]), hoặc đứng bên trái bấm/giữ [R] để nướng Bánh lăn.";
                }
                else if (needsCake)
                {
                    title = "Nướng Bánh lăn bên cánh trái quầy";
                    body = "Đứng cạnh khuôn Elmich, bấm hoặc giữ [R] theo bảng Đang cầm: Cầm ca → Đong bột → Đổ khuôn → Đóng nắp nướng → Lật → Cắt → Sốt → Cuộn → Gói, rồi đặt lên Quầy giao [E].";
                }
                else
                {
                    title = "Pha Trà Olong bên cánh phải quầy";
                    body = "Lấy túi trà ở giá đỏ [E] → Mở túi [F] → Thêm thạch dừa [E] → Thêm thạch chanh [E] → Xúc đá [E] → Giữ [F] lắc đều → Lau túi ở khăn [E] → Đặt lên Quầy giao [E].";
                }
                progress = 0.40f;
                return;
            }

            step = FirstNightStep.TakeOrder;
            badge = "HƯỚNG DẪN ĐƠN ĐẦU · BƯỚC 1/4";
            title = "Đón khách & Nhận đơn đầu tiên";
            body = "Đi tới chiếc xe máy đỗ lề đường hoặc bàn có khách đang ngồi, ngắm vào và bấm [E], rồi chọn «Nhập đơn» → «Gửi tới quầy».";
            progress = 0.20f;
        }

        private static IReadOnlyOrder FindFirstWithStatus(IReadOnlyList<IReadOnlyOrder> orders, OrderStatus status)
        {
            for (int i = 0; i < orders.Count; i++)
            {
                IReadOnlyOrder order = orders[i];
                if (order != null && order.Status == status) { return order; }
            }
            return null;
        }

        private static void ComputePrepNeeds(IReadOnlyOrder order, out bool needsDrink, out bool needsCake)
        {
            needsDrink = false;
            needsCake = false;
            IReadOnlyList<IReadOnlyOrderItem> items = order.Items;
            if (items == null) { return; }
            for (int i = 0; i < items.Count; i++)
            {
                IReadOnlyOrderItem item = items[i];
                if (item.Status == OrderItemStatus.Ready || item.Status == OrderItemStatus.PickedUp || item.Status == OrderItemStatus.Delivered)
                {
                    continue;
                }
                if (item.Kind == ItemKind.Cake) { needsCake = true; }
                else { needsDrink = true; }
            }
        }

        private static string FormatOrigin(OrderOrigin origin)
        {
            if (origin.Type == OrderType.TakeawayVehicle && origin.VehicleId.IsValid)
            {
                return "Xe máy " + origin.VehicleId.Value;
            }
            return origin.TableId.IsValid ? "Bàn " + origin.TableId.Value : "khách";
        }
    }
}
