// Two test classes at a time keeps the shared PostgreSQL container responsive.
[assembly: CollectionBehavior(MaxParallelThreads = 2)]
