-- ============================================
-- WorkHub Database Query Profiling Script
-- Purpose: Identify slow queries and missing indexes
-- ============================================

-- Enable Query Store for query performance tracking
IF NOT EXISTS (SELECT * FROM sys.database_query_store_options WHERE actual_state = 2)
BEGIN
    ALTER DATABASE CURRENT SET QUERY_STORE = ON;
    ALTER DATABASE CURRENT SET QUERY_STORE (
        OPERATION_MODE = READ_WRITE,
        DATA_FLUSH_INTERVAL_SECONDS = 900,
        INTERVAL_LENGTH_MINUTES = 60,
        MAX_STORAGE_SIZE_MB = 1024,
        QUERY_CAPTURE_MODE = AUTO
    );
END
GO

-- ============================================
-- 1. TOP 20 SLOWEST QUERIES
-- ============================================
SELECT TOP 20
    qsq.query_id,
    SUBSTRING(qsqt.query_sql_text, 1, 200) AS query_text,
    qsrs.avg_duration / 1000.0 AS avg_duration_ms,
    qsrs.max_duration / 1000.0 AS max_duration_ms,
    qsrs.avg_cpu_time / 1000.0 AS avg_cpu_ms,
    qsrs.avg_logical_io_reads AS avg_logical_reads,
    qsrs.avg_physical_io_reads AS avg_physical_reads,
    qsrs.count_executions AS execution_count,
    qsrs.last_execution_time,
    CASE 
        WHEN qsrs.avg_duration > 1000000 THEN '?? CRITICAL (>1s)'
        WHEN qsrs.avg_duration > 500000 THEN '?? WARNING (>500ms)'
        ELSE '?? OK'
    END AS performance_status
FROM sys.query_store_query qsq
JOIN sys.query_store_query_text qsqt 
    ON qsq.query_text_id = qsqt.query_text_id
JOIN sys.query_store_plan qsp 
    ON qsq.query_id = qsp.query_id
JOIN sys.query_store_runtime_stats qsrs 
    ON qsp.plan_id = qsrs.plan_id
WHERE qsrs.avg_duration > 100000 -- Only queries > 100ms
ORDER BY qsrs.avg_duration DESC;
GO

-- ============================================
-- 2. TOP RESOURCE-CONSUMING QUERIES
-- ============================================
SELECT TOP 20
    DB_NAME(database_id) AS database_name,
    OBJECT_NAME(objectid, database_id) AS object_name,
    execution_count,
    total_worker_time / 1000 AS total_cpu_ms,
    total_worker_time / execution_count / 1000 AS avg_cpu_ms,
    total_elapsed_time / execution_count / 1000 AS avg_elapsed_ms,
    total_logical_reads,
    total_logical_reads / execution_count AS avg_logical_reads,
    total_physical_reads / execution_count AS avg_physical_reads,
    SUBSTRING(st.text, (qs.statement_start_offset/2)+1,
        ((CASE qs.statement_end_offset
            WHEN -1 THEN DATALENGTH(st.text)
            ELSE qs.statement_end_offset
        END - qs.statement_start_offset)/2) + 1) AS statement_text,
    creation_time,
    last_execution_time
FROM sys.dm_exec_query_stats qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) st
WHERE database_id = DB_ID()
ORDER BY total_worker_time DESC;
GO

-- ============================================
-- 3. MISSING INDEXES (HIGH IMPACT)
-- ============================================
SELECT TOP 20
    OBJECT_NAME(mid.object_id, mid.database_id) AS table_name,
    mid.equality_columns,
    mid.inequality_columns,
    mid.included_columns,
    migs.avg_user_impact AS avg_improvement_pct,
    migs.user_seeks,
    migs.user_scans,
    migs.last_user_seek,
    migs.avg_total_user_cost,
    (migs.avg_user_impact * migs.user_seeks) AS impact_score,
    'CREATE INDEX IX_' + OBJECT_NAME(mid.object_id, mid.database_id) + '_' 
        + REPLACE(REPLACE(ISNULL(mid.equality_columns, ''), ', ', '_'), '[', '') 
        + CASE WHEN mid.inequality_columns IS NOT NULL 
            THEN '_' + REPLACE(REPLACE(mid.inequality_columns, ', ', '_'), '[', '') 
            ELSE '' END
        + ' ON ' + mid.statement 
        + ' (' + ISNULL(mid.equality_columns, '') 
        + CASE WHEN mid.inequality_columns IS NOT NULL 
            THEN ', ' + mid.inequality_columns ELSE '' END + ')'
        + CASE WHEN mid.included_columns IS NOT NULL 
            THEN ' INCLUDE (' + mid.included_columns + ')' ELSE '' END
        AS create_index_statement
FROM sys.dm_db_missing_index_details mid
INNER JOIN sys.dm_db_missing_index_groups mig 
    ON mid.index_handle = mig.index_handle
INNER JOIN sys.dm_db_missing_index_group_stats migs 
    ON mig.index_group_handle = migs.group_handle
WHERE mid.database_id = DB_ID()
    AND migs.avg_user_impact > 50 -- High impact only
ORDER BY impact_score DESC;
GO

-- ============================================
-- 4. INDEX USAGE STATISTICS
-- ============================================
SELECT 
    OBJECT_NAME(ius.object_id) AS table_name,
    i.name AS index_name,
    i.type_desc AS index_type,
    ius.user_seeks,
    ius.user_scans,
    ius.user_lookups,
    ius.user_updates,
    ius.last_user_seek,
    ius.last_user_scan,
    ius.last_user_lookup,
    CASE 
        WHEN ius.user_seeks = 0 AND ius.user_scans = 0 AND ius.user_lookups = 0 
        THEN '? UNUSED - Consider dropping'
        WHEN ius.user_updates > (ius.user_seeks + ius.user_scans + ius.user_lookups) * 10
        THEN '?? HIGH MAINTENANCE - More writes than reads'
        ELSE '? ACTIVE'
    END AS usage_status
FROM sys.dm_db_index_usage_stats ius
INNER JOIN sys.indexes i 
    ON ius.object_id = i.object_id AND ius.index_id = i.index_id
WHERE database_id = DB_ID()
    AND OBJECTPROPERTY(ius.object_id, 'IsUserTable') = 1
    AND i.name IS NOT NULL
ORDER BY 
    CASE 
        WHEN ius.user_seeks = 0 AND ius.user_scans = 0 AND ius.user_lookups = 0 THEN 0
        ELSE 1
    END,
    (ius.user_seeks + ius.user_scans + ius.user_lookups) DESC;
GO

-- ============================================
-- 5. TABLE STATISTICS (SIZE & ROWS)
-- ============================================
SELECT 
    t.name AS table_name,
    s.name AS schema_name,
    p.rows AS row_count,
    CAST(ROUND(((SUM(a.total_pages) * 8) / 1024.00), 2) AS NUMERIC(36, 2)) AS total_space_mb,
    CAST(ROUND(((SUM(a.used_pages) * 8) / 1024.00), 2) AS NUMERIC(36, 2)) AS used_space_mb,
    CAST(ROUND(((SUM(a.total_pages) - SUM(a.used_pages)) * 8) / 1024.00, 2) AS NUMERIC(36, 2)) AS unused_space_mb,
    CASE 
        WHEN p.rows > 1000000 THEN '?? Very Large (>1M rows)'
        WHEN p.rows > 100000 THEN '?? Large (>100K rows)'
        ELSE '?? Normal'
    END AS size_category
FROM sys.tables t
INNER JOIN sys.indexes i ON t.object_id = i.object_id
INNER JOIN sys.partitions p ON i.object_id = p.object_id AND i.index_id = p.index_id
INNER JOIN sys.allocation_units a ON p.partition_id = a.container_id
LEFT OUTER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE t.is_ms_shipped = 0
    AND i.object_id > 255
GROUP BY t.name, s.name, p.rows
ORDER BY p.rows DESC;
GO

-- ============================================
-- 6. BLOCKING AND DEADLOCKS
-- ============================================
SELECT 
    session_id,
    blocking_session_id,
    wait_type,
    wait_time,
    wait_resource,
    SUBSTRING(st.text, (r.statement_start_offset/2)+1,
        ((CASE r.statement_end_offset
            WHEN -1 THEN DATALENGTH(st.text)
            ELSE r.statement_end_offset
        END - r.statement_start_offset)/2) + 1) AS statement_text,
    r.cpu_time,
    r.total_elapsed_time,
    r.reads,
    r.writes
FROM sys.dm_exec_requests r
CROSS APPLY sys.dm_exec_sql_text(r.sql_handle) st
WHERE blocking_session_id <> 0
ORDER BY wait_time DESC;
GO

-- ============================================
-- 7. CACHE HIT RATIO (Should be >95%)
-- ============================================
SELECT 
    DB_NAME() AS database_name,
    (1.0 - (CAST(SUM(CASE WHEN type_desc = 'ROWS DATA' THEN delta_pages_allocated END) AS FLOAT) /
            NULLIF(CAST(SUM(CASE WHEN type_desc = 'ROWS DATA' THEN pages_kb_allocated END) AS FLOAT), 0))) * 100 
            AS buffer_cache_hit_ratio,
    CASE 
        WHEN (1.0 - (CAST(SUM(CASE WHEN type_desc = 'ROWS DATA' THEN delta_pages_allocated END) AS FLOAT) /
                    NULLIF(CAST(SUM(CASE WHEN type_desc = 'ROWS DATA' THEN pages_kb_allocated END) AS FLOAT), 0))) * 100 > 95 
        THEN '? EXCELLENT (>95%)'
        WHEN (1.0 - (CAST(SUM(CASE WHEN type_desc = 'ROWS DATA' THEN delta_pages_allocated END) AS FLOAT) /
                    NULLIF(CAST(SUM(CASE WHEN type_desc = 'ROWS DATA' THEN pages_kb_allocated END) AS FLOAT), 0))) * 100 > 90 
        THEN '?? GOOD (>90%)'
        ELSE '?? POOR (<90%) - Consider adding more memory'
    END AS status
FROM sys.dm_db_file_space_usage;
GO

-- ============================================
-- 8. WAIT STATISTICS
-- ============================================
WITH WaitStats AS (
    SELECT 
        wait_type,
        wait_time_ms,
        waiting_tasks_count,
        signal_wait_time_ms,
        wait_time_ms - signal_wait_time_ms AS resource_wait_time_ms,
        100.0 * wait_time_ms / SUM(wait_time_ms) OVER() AS pct
    FROM sys.dm_os_wait_stats
    WHERE wait_type NOT IN (
        -- Filter out common benign waits
        N'BROKER_EVENTHANDLER', N'BROKER_RECEIVE_WAITFOR',
        N'BROKER_TASK_STOP', N'BROKER_TO_FLUSH',
        N'BROKER_TRANSMITTER', N'CHECKPOINT_QUEUE',
        N'CHKPT', N'CLR_AUTO_EVENT',
        N'CLR_MANUAL_EVENT', N'CLR_SEMAPHORE',
        N'DBMIRROR_DBM_EVENT', N'DBMIRROR_EVENTS_QUEUE',
        N'DBMIRROR_WORKER_QUEUE', N'DBMIRRORING_CMD',
        N'DIRTY_PAGE_POLL', N'DISPATCHER_QUEUE_SEMAPHORE',
        N'EXECSYNC', N'FSAGENT',
        N'FT_IFTS_SCHEDULER_IDLE_WAIT', N'FT_IFTSHC_MUTEX',
        N'HADR_CLUSAPI_CALL', N'HADR_FILESTREAM_IOMGR_IOCOMPLETION',
        N'HADR_LOGCAPTURE_WAIT', N'HADR_NOTIFICATION_DEQUEUE',
        N'HADR_TIMER_TASK', N'HADR_WORK_QUEUE',
        N'KSOURCE_WAKEUP', N'LAZYWRITER_SLEEP',
        N'LOGMGR_QUEUE', N'MEMORY_ALLOCATION_EXT',
        N'ONDEMAND_TASK_QUEUE',
        N'PARALLEL_REDO_WORKER_WAIT_WORK',
        N'PREEMPTIVE_XE_GETTARGETSTATE',
        N'PWAIT_ALL_COMPONENTS_INITIALIZED',
        N'PWAIT_DIRECTLOGCONSUMER_GETNEXT',
        N'QDS_PERSIST_TASK_MAIN_LOOP_SLEEP', N'QDS_ASYNC_QUEUE',
        N'QDS_CLEANUP_STALE_QUERIES_TASK_MAIN_LOOP_SLEEP',
        N'QDS_SHUTDOWN_QUEUE', N'REDO_THREAD_PENDING_WORK',
        N'REQUEST_FOR_DEADLOCK_SEARCH', N'RESOURCE_QUEUE',
        N'SERVER_IDLE_CHECK', N'SLEEP_BPOOL_FLUSH',
        N'SLEEP_DBSTARTUP', N'SLEEP_DCOMSTARTUP',
        N'SLEEP_MASTERDBREADY', N'SLEEP_MASTERMDREADY',
        N'SLEEP_MASTERUPGRADED', N'SLEEP_MSDBSTARTUP',
        N'SLEEP_SYSTEMTASK', N'SLEEP_TASK',
        N'SLEEP_TEMPDBSTARTUP', N'SNI_HTTP_ACCEPT',
        N'SP_SERVER_DIAGNOSTICS_SLEEP', N'SQLTRACE_BUFFER_FLUSH',
        N'SQLTRACE_INCREMENTAL_FLUSH_SLEEP',
        N'SQLTRACE_WAIT_ENTRIES', N'WAIT_FOR_RESULTS',
        N'WAITFOR', N'WAITFOR_TASKSHUTDOWN', N'WAIT_XTP_RECOVERY',
        N'WAIT_XTP_HOST_WAIT', N'WAIT_XTP_OFFLINE_CKPT_NEW_LOG',
        N'WAIT_XTP_CKPT_CLOSE', N'XE_DISPATCHER_JOIN',
        N'XE_DISPATCHER_WAIT', N'XE_TIMER_EVENT'
    )
)
SELECT TOP 20
    wait_type,
    CAST(wait_time_ms / 1000.0 AS DECIMAL(12, 2)) AS wait_time_sec,
    waiting_tasks_count,
    CAST(wait_time_ms / waiting_tasks_count AS DECIMAL(12, 2)) AS avg_wait_ms,
    CAST(pct AS DECIMAL(5, 2)) AS pct,
    CAST(SUM(pct) OVER (ORDER BY wait_time_ms DESC) AS DECIMAL(5, 2)) AS cumulative_pct,
    CASE wait_type
        WHEN 'CXPACKET' THEN 'Parallelism - Consider MAXDOP tuning'
        WHEN 'PAGEIOLATCH_SH' THEN 'Disk I/O - Add more RAM or faster disks'
        WHEN 'PAGEIOLATCH_EX' THEN 'Disk I/O - Add more RAM or faster disks'
        WHEN 'LCK_M_X' THEN 'Locking - Optimize queries or add indexes'
        WHEN 'ASYNC_NETWORK_IO' THEN 'Network - Client consuming data slowly'
        WHEN 'WRITELOG' THEN 'Transaction Log - Faster disk or more RAM'
        ELSE ''
    END AS recommendation
FROM WaitStats
ORDER BY wait_time_ms DESC;
GO

PRINT '========================================';
PRINT 'Database Profiling Complete';
PRINT 'Review the results above for optimization opportunities';
PRINT '========================================';
