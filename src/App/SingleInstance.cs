namespace EzController.App;

sealed class SingleInstance : IDisposable
{
    const string MutexName = @"Local\ez-controller";
    const string WakeName = @"Local\ez-controller-show";

    readonly Mutex mutex;
    readonly EventWaitHandle wake = new(false, EventResetMode.AutoReset, WakeName);

    public SingleInstance()
    {
        mutex = new Mutex(true, MutexName, out var isFirst);
        IsFirst = isFirst;
    }

    public bool IsFirst { get; }

    public void ShowExisting() => wake.Set();

    public IDisposable OnWake(Action reveal) => new Registration(ThreadPool.RegisterWaitForSingleObject(wake,
        (_, _) => reveal(), null, Timeout.Infinite, executeOnlyOnce: false));

    public void Dispose()
    {
        wake.Dispose();
        mutex.Dispose();
    }

    sealed class Registration(RegisteredWaitHandle handle) : IDisposable
    {
        public void Dispose() => handle.Unregister(null);
    }
}
