using Xunit;

// FarmSharp.Sdk.Farm binds to one runtime per process, so two games must never run at once.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
