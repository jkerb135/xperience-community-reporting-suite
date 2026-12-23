namespace XperienceCommunity.Reporting.Loading;

/// <summary>Lets one load at a time query for the same result, so that people who open a dashboard together share one query through the cache.</summary>
internal sealed class TileLoadGate
{
    /// <summary>The results being loaded, each with the number of loads that hold or wait for it. Also the lock for reading and changing itself.</summary>
    private readonly Dictionary<object, Turn> turns = [];

    /// <summary>Waits until no other load holds the key.</summary>
    /// <param name="key">Identifies the result.</param>
    /// <param name="cancellationToken">Stops waiting.</param>
    /// <returns>The turn; dispose it to let the next load in.</returns>
    /// <exception cref="OperationCanceledException">When <paramref name="cancellationToken"/> is canceled while waiting.</exception>
    public async Task<IDisposable> Enter(object key, CancellationToken cancellationToken)
    {
        Turn? turn;
        lock (turns)
        {
            if (!turns.TryGetValue(key, out turn))
            {
                turns[key] = turn = new Turn();
            }

            turn.Users++;
        }

        try
        {
            await turn.Semaphore.WaitAsync(cancellationToken);
        }
        catch
        {
            Leave(key, turn);
            throw;
        }

        return new Exit(this, key, turn);
    }

    /// <summary>Forgets a key once no load holds or waits for it, so that the gate doesn't grow with every result ever loaded.</summary>
    /// <param name="key">Identifies the result.</param>
    /// <param name="turn">The key's turn.</param>
    private void Leave(object key, Turn turn)
    {
        lock (turns)
        {
            if (--turn.Users == 0)
            {
                turns.Remove(key);
                turn.Semaphore.Dispose();
            }
        }
    }

    /// <summary>One result being loaded.</summary>
    private sealed class Turn
    {
        /// <summary>Gets what holds back all loads but one.</summary>
        public SemaphoreSlim Semaphore { get; } = new(1, 1);

        /// <summary>Gets or sets how many loads hold or wait for the result.</summary>
        public int Users { get; set; }
    }

    /// <summary>Ends a load's turn when disposed.</summary>
    /// <param name="gate">The gate.</param>
    /// <param name="key">Identifies the result.</param>
    /// <param name="turn">The key's turn.</param>
    private sealed class Exit(TileLoadGate gate, object key, Turn turn) : IDisposable
    {
        /// <summary>Lets the next load in.</summary>
        public void Dispose()
        {
            turn.Semaphore.Release();
            gate.Leave(key, turn);
        }
    }
}
