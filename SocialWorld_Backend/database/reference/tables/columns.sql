-- Read-only reference from the installed schema; EF migrations own all DDL.
SELECT s.name AS SchemaName, t.name AS TableName, c.column_id, c.name AS ColumnName,
       ty.name AS SqlType, c.max_length AS MaxLengthBytes, c.precision, c.scale,
       c.is_nullable, c.is_identity, dc.name AS DefaultName, dc.definition AS DefaultSql
FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id
JOIN sys.columns c ON c.object_id=t.object_id
JOIN sys.types ty ON ty.user_type_id=c.user_type_id
LEFT JOIN sys.default_constraints dc ON dc.object_id=c.default_object_id
WHERE s.name=N'dbo' ORDER BY t.name,c.column_id;
