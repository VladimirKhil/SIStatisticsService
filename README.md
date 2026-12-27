# SIStatisticsService

Service for collecting SIGame games and packages statistics.

Service accepts game and package info. It returns information about latest finished games and overall game statistic for some platform and language.

The games results, games statistics, and top packages GET endpoints round `from` and `to` to the nearest UTC hour (half hours round up) for both filtering and caching, including when either value is omitted. Other query parameters still distinguish cache entries. Successful responses are cached in memory for 10 minutes, so new reports may take up to 10 minutes to appear; caches are local to each service instance.

# Build

    dotnet build

# Run

## Docker


    docker run -p 5000:5000 vladimirkhil/sistatisticsservice:1.0.15


## Helm

The Helm chart sets the PostgreSQL maximum pool size to 20 connections per pool.
Override `database.maxPoolSize` to change this limit. Each service replica has its
own pool; startup may also create a separate pool for the `postgres` database.
When a pool is full, further connections wait until one is available or the
connection timeout expires. Other deployment methods retain Npgsql's default of
100 unless their connection string sets a different maximum.


    dependencies:
    - name: sistatistics
      version: "1.2.1"
      repository: "https://vladimirkhil.github.io/SIStatisticsService/helm/repo"