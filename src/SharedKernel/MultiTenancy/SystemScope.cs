namespace School.SharedKernel.MultiTenancy;

public class SystemScope : ISystemScope
{
    private int _depth;
    private readonly Stack<string> _reasons = new();

    public bool IsActive => _depth > 0;
    public string Reason => _reasons.Count > 0 ? _reasons.Peek() : string.Empty;

    public IDisposable Begin(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        _depth++;
        _reasons.Push(reason);

        return new ScopeScopeDisposer(this);
    }

    public void Dispose()
    {
        _depth = 0;
        _reasons.Clear();
        GC.SuppressFinalize(this);
    }

    private void ExitScope()
    {
        if (_depth > 0)
        {
            _depth--;
        }
        if (_reasons.Count > 0)
        {
            _reasons.Pop();
        }
    }

    private sealed class ScopeScopeDisposer : IDisposable
    {
        private readonly SystemScope _scope;
        private bool _disposed;

        public ScopeScopeDisposer(SystemScope scope)
        {
            _scope = scope;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            _scope.ExitScope();
        }
    }
}
