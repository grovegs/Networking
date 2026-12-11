using System;
using System.Threading.Tasks;
using System.Threading.Tasks.Sources;
using UnityEngine;

namespace GroveGames.Networking.Unity
{
    internal sealed class UnityHttpTransportCompletion : IValueTaskSource
    {
        private readonly Action<AsyncOperation> _completed;
        private ManualResetValueTaskSourceCore<bool> _source;

        public Action<AsyncOperation> Completed => _completed;

        public UnityHttpTransportCompletion()
        {
            _completed = Complete;
            _source = default;
        }

        public ValueTask WaitAsync()
        {
            return new ValueTask(this, _source.Version);
        }

        public void Reset()
        {
            _source.Reset();
        }

        public void GetResult(short token)
        {
            _source.GetResult(token);
        }

        public ValueTaskSourceStatus GetStatus(short token)
        {
            return _source.GetStatus(token);
        }

        public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
        {
            _source.OnCompleted(continuation, state, token, flags);
        }

        private void Complete(AsyncOperation operation)
        {
            _source.SetResult(true);
        }
    }
}
