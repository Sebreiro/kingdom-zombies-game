using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// The xUnit collection of Tier-1 classes that must not run beside other classes (07-29 1D1-WR-04). xUnit runs a
/// collection with parallelization disabled alone, after the parallel collections, so the C-10 frame median of
/// <see cref="Phase07ConvergenceTests"/> measures the camp readback and the roster rebuild rather than the load of
/// the 100-survivor Coherence populations running at the same time. The 16 ms budget keeps its 07-32 margin: an
/// isolated run measured a 3.4 ms median.
/// </summary>
[CollectionDefinition(name: nameof(Phase07SerialGroup), DisableParallelization = true)]
public sealed class Phase07SerialGroup;
