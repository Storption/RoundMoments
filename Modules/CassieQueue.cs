namespace RoundMoments.Modules
{
    using System.Collections.Generic;
    using Cassie;
    using MEC;
    using Mirror;

    public static class CassieQueue
    {
        private const float MaxWait = 20f;

        // EXILED's Cassie.IsSpeaking only counts what's still queued, and an announcement leaves the queue as it starts.
        private static bool IsBusy => NetworkTime.time < CassieAnnouncementDispatcher.NextAnnouncementTime || CassieAnnouncementDispatcher.AllAnnouncementsPreview.Count > 0;

        public static IEnumerator<float> WaitUntilFree()
        {
            for (float waited = 0f; IsBusy && waited < MaxWait; waited += 0.5f)
                yield return Timing.WaitForSeconds(0.5f);
        }
    }
}
