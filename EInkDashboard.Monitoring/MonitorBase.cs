using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EInkDashboard.Monitoring
{
    // Inject data, lock object, and cancellation token into the monitor so they can be controlled externally
    public abstract class MonitorBase<T>(T data, object lockObject, CancellationToken cancellationToken) : IDisposable
    {
        protected readonly T _data = data;
        protected readonly object _lock = lockObject;
        protected readonly CancellationToken _ct = cancellationToken;

        protected Task? _monitorTask;

        public abstract void BeginMonitoring();

        public abstract void Dispose();
    }
}
