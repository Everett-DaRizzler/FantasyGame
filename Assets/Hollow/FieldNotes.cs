namespace Hollow
{
    public static class FieldNotes
    {
        // Keep the entries in Journey.Names order.
        public static string About(int index) => index switch
        {
            0 => "Take the road downhill to the market and bell tower.",
            1 => "Look north past the skiffs to the snowy peaks.",
            2 => "Look for Iven in his russet coat by the square.",
            3 => "The west road lamps lead to the Thornhart's clearing.",
            4 => "Wild boar east of the bridge. A Briar warden west.",
            5 => "Climb to the snow for mountain ibex and snow hares.",
            6 => "Look west for a red fox and woodland deer.",
            7 => "A Rime giant downhill, a snow wolf at your back.",
            8 => "A Drowned sentry waits beyond each end of the bridge.",
            9 => "Follow the lamps where the twin quays face each other.",
            _ => string.Empty
        };
    }
}
