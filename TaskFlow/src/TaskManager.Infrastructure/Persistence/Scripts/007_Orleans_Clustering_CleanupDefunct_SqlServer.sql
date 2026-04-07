-- Orleans ADO.NET clustering migration (3.7.0+): required by Orleans 8.x membership (CleanupDefunctSiloEntriesKey).
-- Source: https://github.com/dotnet/orleans/blob/main/src/AdoNet/Orleans.Clustering.AdoNet/Migrations/SQLServer-Clustering-3.7.0.sql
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
