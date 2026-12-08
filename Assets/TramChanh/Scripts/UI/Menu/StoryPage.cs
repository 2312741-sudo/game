namespace TramChanh.UI.Menu
{
    /// <summary>One page of the opening story and starting gameplay guide.</summary>
    public readonly struct StoryPage
    {
        public StoryPage(string badge, string title, string subtitle, string body, string highlight, string iconName)
        {
            Badge = badge ?? string.Empty;
            Title = title ?? string.Empty;
            Subtitle = subtitle ?? string.Empty;
            Body = body ?? string.Empty;
            Highlight = highlight ?? string.Empty;
            IconName = iconName ?? string.Empty;
        }

        public string Badge { get; }
        public string Title { get; }
        public string Subtitle { get; }
        public string Body { get; }
        public string Highlight { get; }
        public string IconName { get; }
    }
}
