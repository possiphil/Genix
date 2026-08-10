# Performance Benchmarks

Open **Tools > Genix > Performance Benchmarks** to configure and run unattended, scene-based benchmark campaigns. Benchmark suites are project assets, so the exact scenes, target areas, generation settings, object counts, cache conditions, and deterministic seeds can be reviewed and versioned.

## Measurement variants

- **Primary** measures the production generation core with one external high-resolution timer. Internal timing probes, preview rendering, hierarchy application, logging, result hashing, scene loading, warm-up, cache clearing, memory snapshots, and file output are outside this boundary.
- **Diagnostic** repeats the same case with Genix phase instrumentation enabled. Use its component values to explain Primary results, not as the authoritative total runtime.

Primary and Diagnostic plans are hashed outside the timed section. The export reports mismatches, making profiler-induced semantic changes visible.

## Cache conditions

- **Cold** clears Genix area, candidate, and scene-object caches before every measured sample. Unmeasured code warm-ups run first, and the caches are cleared again afterward.
- **Warm** primes reusable data once per scenario, measurement variant, and object count. Independent seeds model repeated designer previews; the candidate cache is cleared between equal-seed repetitions so repetitions estimate timing noise instead of cache lookup speed.

Scene loading and a configurable number of settle frames happen before measurements. Unity must use **Release** code optimization and the Unity Profiler must be disabled for a campaign.

