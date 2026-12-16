from fastapi import FastAPI, HTTPException
import ml_models

app = FastAPI(
    title="KnitFlow ML Model",
    description="PostgreSQL ile çift yönlü çalışan Çuval Süresi & Termin Riski Makine Öğrenmesi API'si",
    version="1.0.0",
)

@app.get("/")
def health():
    return {"status": "ok","service": "KnitFlow ML Service"}

@app.post("/train")
def train():
    try:
        return ml_models.train_models()
    except Exception as e:
        raise HTTPException(status_code=400, detail=str(e))



@app.post("/predict")
def predict():
    try:
        predictions = ml_models.predict_active_orders()
        return {"count": len(predictions), "predictions": predictions}
    except Exception as e:
        raise HTTPException(status_code=400, detail=str(e))

@app.post("/train-and-predict")
def train_and_predict():
    try:
        train_results = ml_models.train_models()
        predictions = ml_models.predict_active_orders()
        return{
            "training": train_results,
            "predictions": predictions
        }
    except Exception as e:
        raise HTTPException(status_code=400, detail=str(e))
if __name__ == "__main__":
    import uvicorn
    uvicorn.run("main:app", host="127.0.0.1", port=8000, reload=True)   