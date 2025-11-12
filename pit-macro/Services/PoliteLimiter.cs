using System;
using System.Threading.Tasks;

namespace pit_macro.Services
{
    /// <summary>
    /// Tiny retry helper used by API clients (FRED, etc.).
    /// </summary>
    public static class PoliteLimiter
    {
        public static async Task<T> WithRetries<T>(Func<Task<T>> work, int attempts = 3, int baseDelayMs = 250)
        {
            if (work == null) throw new ArgumentNullException(nameof(work));
            var delay = baseDelayMs;

            Exception? last = null;
            for (int i = 0; i < attempts; i++)
            {
                try { return await work().ConfigureAwait(false); }
                catch (Exception ex)
                {
                    last = ex;
                    await Task.Delay(delay).ConfigureAwait(false);
                    delay = Math.Min(delay * 2, 5000);
                }
            }
            throw last ?? new InvalidOperationException("WithRetries failed.");
        }
    }
}
