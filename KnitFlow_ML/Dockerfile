FROM python:3.13-slim

WORKDIR /app

# Önce sadece paket listesini kopyala (sonraki build'ler hızlı olsun)
COPY KnitFlow_ML/requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

# Python kodlarını ve mevcut .pkl modellerini kopyala
COPY KnitFlow_ML/ .

EXPOSE 8000

# 0.0.0.0: Docker iç ağındaki KnitFlow_Api erişebilsin diye
CMD ["uvicorn", "main:app", "--host", "0.0.0.0", "--port", "8000"]