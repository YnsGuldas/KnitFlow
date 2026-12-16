import os
import psycopg2
import pandas as pd
from dotenv import load_dotenv

load_dotenv()

def get_connection():
    return psycopg2.connect(
        host=os.getenv("DB_HOST", "localhost"),
        port=os.getenv("DB_PORT", "5432"),
        dbname=os.getenv("DB_NAME", "knitFlow_db"),
        user=os.getenv("DB_USER", "postgres"),
        password=os.getenv("DB_PASSWORD", ""),
    )


def query_to_df(sql: str) -> pd.DataFrame:
    conn = get_connection()
    try:
        with conn.cursor() as cur:
            cur.execute(sql)
            rows = cur.fetchall()
            cols = [desc[0] for desc in cur.description]
            return pd.DataFrame(rows, columns=cols)
    finally:
        conn.close()


def get_completed_bags_df() -> pd.DataFrame:
    sql = """
        SELECT
            b."BagId",
            b."PlannedQty",
            o."BagCapacity",
            COALESCE((SELECT SUM(pc."Multiplier") FROM "ProductComponents" pc WHERE pc."OrderId" = o."OrderNo"), 0) AS "ComponentCount",
            COALESCE((SELECT SUM(pc."Multiplier" * pc."ComponentTime") FROM "ProductComponents" pc WHERE pc."OrderId" = o."OrderNo"), 0) AS "KompleMinutes",
            EXTRACT(EPOCH FROM (b."CompletedAt" - b."StartedAt")) / 60.0 AS "ActualBagMinutes"
        FROM "Bags" b
        JOIN "Distribution" d ON d."DistributionId" = b."DistributionId"
        JOIN "Orders" o ON o."OrderNo" = d."OrderId"
        WHERE b."Status" = 'Tamamlandı'
          AND b."StartedAt" IS NOT NULL
          AND b."CompletedAt" IS NOT NULL;
    """
    return query_to_df(sql)

def get_completed_orders_df() -> pd.DataFrame:
    sql = """
        SELECT
            o."OrderNo",
            o."BagCapacity",
            COALESCE((SELECT SUM(pc."Multiplier") FROM "ProductComponents" pc WHERE pc."OrderId" = o."OrderNo"), 0) AS "ComponentCount",
            COALESCE((SELECT SUM(pc."Multiplier" * pc."ComponentTime") FROM "ProductComponents" pc WHERE pc."OrderId" = o."OrderNo"), 0) AS "KompleMinutes",
            COALESCE((SELECT SUM(d."PlannedQty") FROM "Distribution" d WHERE d."OrderId" = o."OrderNo"), 0) AS "TotalPlannedQty",
            COALESCE((SELECT COUNT(*) FROM "Bags" b JOIN "Distribution" d ON d."DistributionId" = b."DistributionId" WHERE d."OrderId" = o."OrderNo"), 0) AS "TotalBags",
            (o."DeliveryDate" - o."StartedAt"::date) AS "AllowedDays",
            CASE WHEN o."CompletedAt"::date > o."DeliveryDate" THEN 1 ELSE 0 END AS "IsDelayed"
        FROM "Orders" o
        WHERE o."Status" = 'Tamamlandı'
          AND o."StartedAt" IS NOT NULL
          AND o."CompletedAt" IS NOT NULL;
    """
    return query_to_df(sql)

def get_active_orders_df() -> pd.DataFrame:
    sql = """
        SELECT
            o."OrderNo",
            o."OrderName",
            o."BagCapacity",
            COALESCE((SELECT SUM(pc."Multiplier") FROM "ProductComponents" pc WHERE pc."OrderId" = o."OrderNo"), 0) AS "ComponentCount",
            COALESCE((SELECT SUM(pc."Multiplier" * pc."ComponentTime") FROM "ProductComponents" pc WHERE pc."OrderId" = o."OrderNo"), 0) AS "KompleMinutes",
            COALESCE((SELECT SUM(d."PlannedQty") FROM "Distribution" d WHERE d."OrderId" = o."OrderNo"), 0) AS "TotalPlannedQty",
            COALESCE((SELECT COUNT(*) FROM "Bags" b JOIN "Distribution" d ON d."DistributionId" = b."DistributionId" WHERE d."OrderId" = o."OrderNo"), 0) AS "TotalBags",
            COALESCE((SELECT COUNT(*) FROM "Bags" b JOIN "Distribution" d ON d."DistributionId" = b."DistributionId" WHERE d."OrderId" = o."OrderNo" AND b."Status" <> 'Tamamlandı'), 0) AS "RemainingBags",
            (o."DeliveryDate" - COALESCE(o."StartedAt", o."CreatedAt")::date) AS "AllowedDays",
            (o."DeliveryDate" - CURRENT_DATE) AS "DaysLeft"
        FROM "Orders" o
        WHERE o."Status" IN ('Bekliyor', 'Üretimde');
    """
    return query_to_df(sql)

def save_prediction(order_no: int, est_bag_minutes: int, delay_risk_days: int, remaining_work_hours: float):
    sql = """
        INSERT INTO "MlPredictions" ("OrderId", "EstimatedBagMinutes", "DelayRiskDays", "RemainingWorkHours", "PredictedAt")
        VALUES (%s, %s, %s, %s, NOW());
    """
    conn = get_connection()
    try:
        with conn.cursor() as cur:
            cur.execute(sql, (order_no, est_bag_minutes, delay_risk_days, remaining_work_hours))
        conn.commit()
    finally:
        conn.close()

def get_workshop_settings() -> tuple[int, float]:
    sql = """
        SELECT "MachineCount", "DailyWorkHours"
        FROM "WorkshopSettings"
        ORDER BY "SettingId"
        LIMIT 1;
    """
    conn = get_connection()
    try:
        with conn.cursor() as cur:
            cur.execute(sql)
            row = cur.fetchone()
            if row:
                return int(row[0]), float(row[1])
            return 8, 23.0  # Tablo boşsa varsayılan değerler
    finally:
        conn.close()