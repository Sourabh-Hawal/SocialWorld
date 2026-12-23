-- Read-only index inventory, including uniqueness and filters.
SELECT t.name AS TableName, i.name AS IndexName, i.is_unique, i.is_primary_key,
       i.filter_definition, c.name AS ColumnName, ic.key_ordinal, ic.is_included_column
FROM sys.tables t JOIN sys.indexes i ON i.object_id=t.object_id
JOIN sys.index_columns ic ON ic.object_id=t.object_id AND ic.index_id=i.index_id
JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=ic.column_id
WHERE i.name IS NOT NULL ORDER BY t.name,i.name,ic.key_ordinal,ic.index_column_id;
