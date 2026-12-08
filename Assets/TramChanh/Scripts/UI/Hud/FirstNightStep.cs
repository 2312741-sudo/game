namespace TramChanh.UI.Hud
{
    /// <summary>Live onboarding steps shown during the player's very first order.</summary>
    public enum FirstNightStep
    {
        TakeOrder = 0,
        PrepareItem = 1,
        PlaceOnReady = 2,
        PickUpReady = 3,
        DeliverOrder = 4,
        Completed = 5,
        Hidden = 6
    }
}
