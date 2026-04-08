-- ============================================================================
-- 007_Orleans_Clustering_CleanupDefunct_SqlServer.sql
-- ----------------------------------------------------------------------------
-- Adds CleanupDefunctSiloEntriesKey to OrleansQuery (Orleans 8.x membership).
-- Idempotent INSERT ... WHERE NOT EXISTS. Source template:
-- https://github.com/dotnet/orleans/blob/main/src/AdoNet/Orleans.Clustering.AdoNet/Migrations/SQLServer-Clustering-3.7.0.sql
-- Run after 005 so OrleansQuery exists.
-- ============================================================================
INSERT INTO OrleansQuery(QueryKey, QueryText)
SELECT
	'CleanupDefunctSiloEntriesKey',
	'DELETE FROM OrleansMembershipTable
	WHERE DeploymentId = @DeploymentId
	AND @DeploymentId IS NOT NULL
	AND IAmAliveTime < @IAmAliveTime
	AND Status != 3;
	'
WHERE NOT EXISTS 
( 
	SELECT 1 
	FROM OrleansQuery oqt
	WHERE oqt.[QueryKey] = 'CleanupDefunctSiloEntriesKey'
);
