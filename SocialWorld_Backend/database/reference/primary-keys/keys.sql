-- Read-only keys, in component order.
SELECT t.name AS TableName, k.name AS PrimaryKeyName, c.name AS ColumnName, ic.key_ordinal
FROM sys.key_constraints k JOIN sys.tables t ON t.object_id=k.parent_object_id
JOIN sys.index_columns ic ON ic.object_id=t.object_id AND ic.index_id=k.unique_index_id
JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=ic.column_id
WHERE k.type='PK' ORDER BY t.name,ic.key_ordinal;
