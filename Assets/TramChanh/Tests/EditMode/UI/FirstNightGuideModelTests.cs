using System.Collections.Generic;
using NUnit.Framework;
using TramChanh.Content;
using TramChanh.Core;
using TramChanh.Interaction;
using TramChanh.Orders;
using TramChanh.UI.Hud;
using UnityEngine;

namespace TramChanh.Tests.EditMode.UI
{
    public sealed class FirstNightGuideModelTests
    {
        private static readonly ItemRequest[] DrinkOnly = { new ItemRequest("drink.slice", 1) };
        private static readonly ItemRequest[] CakeOnly = { new ItemRequest("cake.dev.tbd", 1) };

        private readonly ActorRef _lobby = new ActorRef(1);
        private EventBus _events;
        private ManualClock _clock;
        private OrderService _orders;
        private StallTicketQueue _queue;
        private ReadyShelf _shelf;
        private HeldItemSlot _hands;
        private double _now;
        private int _preparation;

        [SetUp]
        public void SetUp()
        {
            _events = new EventBus();
            _clock = new ManualClock();
            _orders = new OrderService(_clock, _events, new SequentialIdGenerator(), new ContentDatabase(new[]
            {
                new KeyValuePair<string, ItemKind>("drink.slice", ItemKind.Drink),
                new KeyValuePair<string, ItemKind>("cake.dev.tbd", ItemKind.Cake)
            }));
            _queue = new StallTicketQueue(_orders);
            _shelf = new ReadyShelf(_orders, _queue, 1, 1);
            _hands = new HeldItemSlot(_events);
            _now = 0d;
            _preparation = 0;
        }

        [TearDown]
        public void TearDown()
        {
            Assert.That(_orders.ObserverFaults, Is.Empty);
            _shelf.Dispose();
            _events.Dispose();
        }

        [Test]
        public void TracksDrinkOrderThroughEveryStageAndAutoHidesAfterCompletion()
        {
            using var guide = new FirstNightGuideModel(_orders, _hands, _events, () => _now);
            Assert.That(guide.IsVisible, Is.True);
            Assert.That(guide.Step, Is.EqualTo(FirstNightStep.TakeOrder));

            OrderOrigin tableOrigin = OrderOrigin.ForTable(new TableId(3));
            OrderId orderId = _orders.RequestService(tableOrigin, new CustomerId(1), DrinkOnly).Value;
            Assert.That(guide.Step, Is.EqualTo(FirstNightStep.TakeOrder));

            Assert.That(_orders.BeginTaking(orderId, _lobby, tableOrigin).IsSuccess, Is.True);
            Assert.That(_orders.Enter(orderId, DrinkOnly).IsSuccess, Is.True);
            Assert.That(_orders.SendToStall(orderId).IsSuccess, Is.True);
            Assert.That(guide.Step, Is.EqualTo(FirstNightStep.PrepareItem));
            Assert.That(guide.Body, Does.Contain("giá đỏ"));

            Result<OrderItemRef> claim = _queue.ClaimNext(ItemKind.Drink, new PreparationId(++_preparation));
            Assert.That(claim.IsSuccess, Is.True);
            var drink = new StubPreparedItem(ItemKind.Drink, claim.Value);
            Assert.That(_hands.TryPickUp(drink), Is.True);
            Assert.That(guide.Step, Is.EqualTo(FirstNightStep.PrepareItem));

            drink.Finished = true;
            guide.Tick();
            Assert.That(guide.Step, Is.EqualTo(FirstNightStep.PlaceOnReady));

            Assert.That(_hands.TryRelease(), Is.True);
            Assert.That(_shelf.PlaceReady(drink).IsSuccess, Is.True);
            Assert.That(guide.Step, Is.EqualTo(FirstNightStep.PickUpReady));

            Assert.That(_shelf.PickUp(orderId, _lobby).IsSuccess, Is.True);
            Assert.That(guide.Step, Is.EqualTo(FirstNightStep.DeliverOrder));
            Assert.That(guide.Title, Does.Contain("Bàn 3"));

            var delivery = (IOrderDelivery)_orders;
            Assert.That(delivery.Deliver(orderId, _lobby, new DeliveryTarget(tableOrigin, new CustomerId(1))).IsSuccess, Is.True);
            Assert.That(delivery.Complete(orderId).IsSuccess, Is.True);
            Assert.That(guide.Step, Is.EqualTo(FirstNightStep.Completed));
            Assert.That(guide.IsVisible, Is.True);

            _now += FirstNightGuideModel.CompletedHoldSeconds - 0.5d;
            guide.Tick();
            Assert.That(guide.Step, Is.EqualTo(FirstNightStep.Completed));

            _now += 1d;
            guide.Tick();
            Assert.That(guide.Step, Is.EqualTo(FirstNightStep.Hidden));
            Assert.That(guide.IsVisible, Is.False);
        }

        [Test]
        public void ShowsCakeRecipeHintForCakeOrderAndDismissHidesImmediately()
        {
            using var guide = new FirstNightGuideModel(_orders, _hands, _events, () => _now);
            OrderOrigin vehicleOrigin = OrderOrigin.ForVehicle(new VehicleId(1));
            OrderId orderId = _orders.RequestService(vehicleOrigin, new CustomerId(2), CakeOnly).Value;
            Assert.That(_orders.BeginTaking(orderId, _lobby, vehicleOrigin).IsSuccess, Is.True);
            Assert.That(_orders.Enter(orderId, CakeOnly).IsSuccess, Is.True);
            Assert.That(_orders.SendToStall(orderId).IsSuccess, Is.True);

            Assert.That(guide.Step, Is.EqualTo(FirstNightStep.PrepareItem));
            Assert.That(guide.Body, Does.Contain("[R]"));

            guide.Dismiss();
            Assert.That(guide.IsVisible, Is.False);
            Assert.That(guide.Step, Is.EqualTo(FirstNightStep.Hidden));
        }

        private sealed class StubPreparedItem : IHoldable, IPreparedItem
        {
            private bool _ready;
            public StubPreparedItem(ItemKind kind, OrderItemRef binding) { Kind = kind; BoundItem = binding; }
            public ItemKind Kind { get; }
            public OrderItemRef BoundItem { get; }
            public bool Finished { get; set; }
            public bool IsFinished => Finished;
            public int Quality => 100;
            public Transform HandGrip => null;
            public void OnPickedUp(IHeldItemSlot hands) { }
            public void OnReleased() { }

            public Result MarkReady()
            {
                if (_ready) { return Result.Fail("ready.already_ready"); }
                _ready = true;
                return Result.Success();
            }
        }
    }
}
