using Xunit;

// UnreachableBranchCoverageTests mutates TargetFrameworks.All (static). Keep the suite sequential
// so other tests never observe a temporarily injected TFM.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
