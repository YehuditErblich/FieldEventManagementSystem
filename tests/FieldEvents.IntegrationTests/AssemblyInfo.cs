// Every test class shares the two SQL Server test databases, which each fixture recreates; running in parallel would collide.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
