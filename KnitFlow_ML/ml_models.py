import os
import math
import joblib
import pandas as pd
from sklearn.model_selection import train_test_split
from sklearn.preprocessing import StandardScaler
from sklearn.pipeline import Pipeline
from sklearn.ensemble import RandomForestRegressor, RandomForestClassifier
from sklearn.metrics import (
    mean_absolute_error,
    r2_score,
    accuracy_score,
    precision_score,
    recall_score,
    f1_score, root_mean_squared_error,
)
import db

MODEL_DIR = "models"
BAG_MODEL_PATH = os.path.join(MODEL_DIR, "bag_time_model.pkl")
RISK_MODEL_PATH = os.path.join(MODEL_DIR, "delay_risk_model.pkl")

BAG_FEATURES = ["PlannedQty","BagCapacity","ComponentCount","KompleMinutes"]
ORDER_FEATURES = ["TotalBags","TotalPlannedQty","ComponentCount","KompleMinutes","AllowedDays"]

def train_models() -> dict:
    os.makedirs(MODEL_DIR, exist_ok=True)
    df_bags = db.get_completed_bags_df()

    for col in BAG_FEATURES +["ActualBagMinutes"]:
        df_bags[col] = pd.to_numeric(df_bags[col], errors="coerce")

    df_bags = df_bags.dropna()
    df_bags = df_bags[(df_bags["ActualBagMinutes"] >= 10) & (df_bags["ActualBagMinutes"] <= 2400)]

    if len(df_bags) < 10:
        raise ValueError("Çuval modeli eğitimi için en az 10 tamamlanmış çuval gerekir.")

    X_bag = df_bags[BAG_FEATURES]
    y_bag = df_bags["ActualBagMinutes"]

    X_train_b, X_test_b, y_train_b, y_test_b = train_test_split(
        X_bag, y_bag, test_size=0.2, random_state=42
    )

    bag_pipeline = Pipeline([
        ("scaler", StandardScaler()),
        ("model",RandomForestRegressor(n_estimators=100, random_state=42))
    ])
    bag_pipeline.fit(X_train_b, y_train_b)

    y_pred_b = bag_pipeline.predict(X_test_b)
    bag_metrics = {
        "algorithm": "RandomForestRegressor",
        "train_samples": int(len(X_train_b)),
        "test_samples": int(len(X_test_b)),
        "mae_minutes": round(float(mean_absolute_error(y_test_b, y_pred_b)), 2),
        "rmse_minutes": round(float(root_mean_squared_error(y_test_b, y_pred_b)), 2),
        "r2_score": round(float(r2_score(y_test_b, y_pred_b)), 4),
    }

    joblib.dump(bag_pipeline, BAG_MODEL_PATH)
    df_order = db.get_completed_orders_df()

    for col in ORDER_FEATURES + ["IsDelayed"]:
        df_order[col] = pd.to_numeric(df_order[col], errors="coerce")

    df_order = df_order.dropna()

    if len(df_order) < 10:
        raise ValueError("Risk modeli eğitimi için en az 10 tamamlanmış sipariş gerekir.")

    x_ord = df_order[ORDER_FEATURES]
    y_ord = df_order["IsDelayed"].astype(int)

    strat = y_ord if y_ord.nunique() > 1 else None
    X_train_o, X_test_o, y_train_o, y_test_o = train_test_split(
        x_ord, y_ord, test_size=0.2, random_state=42, stratify=strat
    )

    risk_pipeline = Pipeline([
        ("scaler", StandardScaler()),
        ("model",RandomForestClassifier(n_estimators=100, random_state=42))
    ])

    risk_pipeline.fit(X_train_o, y_train_o)

    y_pred_o = risk_pipeline.predict(X_test_o)
    acc = float(accuracy_score(y_test_o, y_pred_o))
    risk_metrics = {
        "algorithm": "RandomForestClassifier",
        "train_samples": int(len(X_train_o)),
        "test_samples": int(len(X_test_o)),
        "accuracy": round(acc, 4),
        "error_rate": round(1.0 - acc, 4),
        "precision" : round(float(precision_score(y_test_o, y_pred_o,zero_division = 0)), 4),
        "recall": round(float(recall_score(y_test_o, y_pred_o,zero_division = 0)), 4),
        "f1_score": round(float(f1_score(y_test_o, y_pred_o,zero_division = 0)), 4)
    }

    joblib.dump(risk_pipeline, RISK_MODEL_PATH)

    return {
        "message": "Her iki ML modeli PostgreSQL verisiyle eğitildi ve .pkl olarak kaydedildi.",
        "bag_metrics": bag_metrics,
        "delay_risk_metrics": risk_metrics,
    }

def predict_active_orders() -> list[dict]:
    if not os.path.exists(BAG_MODEL_PATH) or not os.path.exists(RISK_MODEL_PATH):
        raise FileNotFoundError("Eğitilmiş model (.pkl) bulunamadı! Önce /train Çalıştırın.")
    bag_model = joblib.load(BAG_MODEL_PATH)
    risk_model = joblib.load(RISK_MODEL_PATH)

    df_active = db.get_active_orders_df()
    if df_active.empty:
        return []

    result = []

    _, daily_work_hours = db.get_workshop_settings()

    for _, row in df_active.iterrows():
        order_no = int(row["OrderNo"])
        remaining_bags = int(row["RemainingBags"])
        days_left = int(row["DaysLeft"])

        bag_input = pd.DataFrame([{
            "PlannedQty": float(row["BagCapacity"]),
            "BagCapacity": float(row["BagCapacity"]),
            "ComponentCount": float(row["ComponentCount"]),
            "KompleMinutes": float(row["KompleMinutes"]),
        }])

        est_bag_minutes = max(1, int(round(float(bag_model.predict(bag_input)[0]))))

        remaining_work_hours = round((remaining_bags * est_bag_minutes / 60.0), 2)

        order_input = pd.DataFrame([{
            "TotalBags": float(row["TotalBags"]),
            "TotalPlannedQty": float(row["TotalPlannedQty"]),
            "ComponentCount": float(row["ComponentCount"]),
            "KompleMinutes": float(row["KompleMinutes"]),
            "AllowedDays": float(row["AllowedDays"])
        }])

        is_delayed_pred = int(risk_model.predict(order_input)[0])

        needed_days = math.ceil(remaining_work_hours / daily_work_hours) if remaining_work_hours > 0 else 0

        if needed_days > max(0, days_left):
            delay_risk_days = needed_days - max(0, days_left)
        elif is_delayed_pred == 1 and remaining_work_hours > 0:
            delay_risk_days = 1
        else:
            delay_risk_days = 0

        db.save_prediction(order_no, est_bag_minutes, delay_risk_days, remaining_work_hours)

        result.append({
            "orderNo": order_no,
            "orderName": row["OrderName"],
            "estimatedBagMinutes": est_bag_minutes,
            "remainingWorkHours": remaining_work_hours,
            "delayRiskDays": delay_risk_days,
            "riskLabel": "Zamanında" if delay_risk_days == 0 else f"+{delay_risk_days} gün gecikme riski",
        })

    return result


