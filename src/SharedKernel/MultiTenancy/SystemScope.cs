namespace School.SharedKernel.MultiTenancy;

public class SystemScope : ISystemScope
{
    private bool _isActive;
    private string _reason = string.Empty;

    public bool IsActive => _isActive;
    public string Reason => _reason;

    public IDisposable Begin(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        _isActive = true;
        _reason = reason;

        return new ScopeScopeDisposer(this);
    }

    public void Dispose()
    {
        _isActive = false;
        _reason = string.Empty;
        GC.SuppressFinalize(this);
    }

    private sealed class ScopeScopeDisposer : IDisposable
    {
        private readonly SystemScope _scope;

        public ScopeScopeDisposer(SystemScope scope)
        {
            _scope = scope;
        }

        public void Dispose()
        {
            _scope.Dispose();
        }
    }
}
