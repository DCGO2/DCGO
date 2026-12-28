using System;
using System.Collections.Generic;

public static class AsADigimonDigivolutionContext
{
    private static HashSet<Permanent> _targetPermanents =
        new HashSet<Permanent>();

    public static bool IsTreatedAsDigimon(Permanent permanent)
    {
        return permanent != null
            && _targetPermanents.Contains(permanent);
    }

    public static IDisposable Begin(IEnumerable<Permanent> targetPermanents)
    {
        HashSet<Permanent> previousTargets = _targetPermanents;

        _targetPermanents = new HashSet<Permanent>();

        if (targetPermanents != null)
        {
            foreach (Permanent permanent in targetPermanents)
            {
                if (permanent != null)
                {
                    _targetPermanents.Add(permanent);
                }
            }
        }

        return new Scope(previousTargets);
    }

    private class Scope : IDisposable
    {
        private HashSet<Permanent> _previousTargets;
        private bool _disposed;

        public Scope(HashSet<Permanent> previousTargets)
        {
            _previousTargets = previousTargets;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _targetPermanents = _previousTargets;
                _previousTargets = null;
                _disposed = true;
            }
        }
    }
}