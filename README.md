# SIStatisticsService

Service for collecting SIGame games and packages statistics.

Service accepts game and package info. It returns information about latest finished games and overall game statistic for some platform and language.

The games results, games statistics, and top packages GET endpoints cache successful responses in memory for 10 minutes per request URL and query parameters. New reports may therefore take up to 10 minutes to appear; caches are local to each service instance.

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