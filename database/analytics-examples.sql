-- Run against eventify_dw after the first load.
-- Monthly registrations by category and format, including subtotals and grand totals.
SELECT d.year,d.month,e.category,e.format,
       GROUPING(d.year,d.month,e.category,e.format) AS grouping_mask,
       count(*) AS registrations
FROM dw.fact_registration r
JOIN dw.dim_date d USING(date_key)
JOIN dw.dim_event e USING(event_key)
GROUP BY GROUPING SETS ((d.year,d.month,e.category,e.format),(d.year,d.month),())
ORDER BY d.year,d.month,e.category,e.format;

SELECT e.category,e.format,GROUPING(e.category,e.format) AS grouping_mask,count(*) AS registrations
FROM dw.fact_registration r JOIN dw.dim_event e USING(event_key)
GROUP BY CUBE(e.category,e.format);

-- Capacity is measured once per event and snapshot date. Never sum snapshots across dates.
SELECT date_key,sum(approved) approved,sum(capacity) capacity,
       round(100.0*sum(approved)/nullif(sum(capacity),0),2) occupancy_percent
FROM dw.fact_event_daily_snapshot GROUP BY date_key ORDER BY date_key;

SELECT title,attendance,attendance_percent,observed_at FROM mart.event_metrics ORDER BY event_at DESC;
