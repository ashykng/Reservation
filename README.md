# Reservation

## Local development with Aspire

Run the AppHost from the repository root:

```sh
dotnet run --project backend/src/AppHost
```

Aspire creates/references PostgreSQL and Redis and injects their connection strings into the Web API. It also provides the Gateway URL to Next.js as `BACKEND_API_URL`. Values are passed directly to each service process; Aspire does not need or generate a `.env` file. Do not put credentials in checked-in `launchSettings.json`; for optional Telegram credentials, use AppHost user-secrets as shown below.

### Android and iOS app

The Kotlin Multiplatform client lives in [Mobile/README.md](Mobile/README.md). It displays the Aspire-hosted frontend in Android WebView and iOS WKWebView. Aspire keeps the frontend at `http://localhost:3000`; Android emulators use `http://10.0.2.2:3000`, while the iOS simulator uses `http://localhost:3000`. Start Aspire first, then run the desired native app from Android Studio or Xcode.

## Docker deployment

```sh
# Compose is independent of Aspire; pass deployment values through your shell/CI secret store.
export POSTGRES_PASSWORD='<LONG-RANDOM-PASSWORD>'
export PUBLIC_DOMAIN='reservation.example.com'
# Optional Telegram integration:
export TELEGRAM_BOT_TOKEN=''
export TELEGRAM_WEBHOOK_SECRET=''

docker compose up -d --build

docker compose ps
docker compose logs -f web
```

Requirements:

- DNS A/AAAA records for `PUBLIC_DOMAIN` pointing to the server
- Ports `80`, `443`, and `443/udp` open in the server firewall
- A Linux server with Docker Engine and Docker Compose

No `.env` file is used. Do not put production credentials in a checked-in launch profile. For local development, prefer the Aspire AppHost; its resource references provide PostgreSQL, Redis, and service URLs directly to each service without creating an intermediate `.env` file. Optional Telegram credentials can be supplied to AppHost through .NET user-secrets:

```sh
dotnet user-secrets set "Telegram:BotToken" '<BOT-TOKEN>' --project backend/src/AppHost/AppHost.csproj
dotnet user-secrets set "Telegram:WebhookSecret" '<WEBHOOK-SECRET>' --project backend/src/AppHost/AppHost.csproj
```

Caddy automatically obtains HTTPS certificates for `PUBLIC_DOMAIN`. The `/api/*` routes go to the Gateway and all other routes go to Next.js.

Telegram webhook, replace the domain and values:

```sh
curl -X POST "https://api.telegram.org/bot<TOKEN>/setWebhook" \
  -H "Content-Type: application/json" \
  -d '{"url":"https://reservation.example.com/api/telegram/webhook","secret_token":"<TELEGRAM_WEBHOOK_SECRET>","allowed_updates":["message","callback_query"]}'

curl "https://api.telegram.org/bot<TOKEN>/getWebhookInfo"
```

Useful operations:

```sh
docker compose down
docker compose down -v # deletes database and Redis data
docker compose logs -f web gateway frontend caddy
```

## Kubernetes deployment with LoadBalancer

The application Services are internal `ClusterIP` Services. The public entry point is an NGINX Ingress controller whose Service is `type: LoadBalancer`; the controller distributes requests to the frontend and Gateway, and Kubernetes Services distribute them across ready replicas. The cluster must provide a LoadBalancer implementation (a cloud provider or MetalLB on bare metal). An Ingress resource by itself does not create an external IP.

The Kubernetes manifests provide:

- NGINX Ingress routing `/api` to the Gateway and `/` to Next.js
- 2–6 replicas for Web API, Gateway, and Next.js
- Stateful PostgreSQL storage
- Persistent Redis storage
- Redis-backed shared ASP.NET Data Protection keys so bearer tokens work across API replicas
- Secret-based database credentials (Telegram secrets are optional)
- Readiness, liveness, startup probes, PodDisruptionBudgets, and CPU autoscaling

PostgreSQL and Redis are single-instance workloads here, not highly available database clusters. Use managed services or a database operator for production HA/backups. A StorageClass that supports persistent volumes is required.

### 1. Build and publish images

```sh
docker build -t <REGISTRY>/reservation-web:<TAG> --target web ./backend
docker build -t <REGISTRY>/reservation-gateway:<TAG> --target gateway ./backend
docker build -t <REGISTRY>/reservation-frontend:<TAG> ./frontend
docker push <REGISTRY>/reservation-web:<TAG>
docker push <REGISTRY>/reservation-gateway:<TAG>
docker push <REGISTRY>/reservation-frontend:<TAG>
```

The cluster must be able to pull these images. Patch the deployments after they have been created, or update the image names in `k8s/20-web.yaml`, `k8s/21-gateway.yaml`, and `k8s/22-frontend.yaml` before applying:

```sh
kubectl -n reservation set image deployment/web web=<REGISTRY>/reservation-web:<TAG>
kubectl -n reservation set image deployment/gateway gateway=<REGISTRY>/reservation-gateway:<TAG>
kubectl -n reservation set image deployment/frontend frontend=<REGISTRY>/reservation-frontend:<TAG>
```

### 2. Install an ingress controller and LoadBalancer

Install a LoadBalancer implementation first. Cloud Kubernetes providers commonly supply one; on bare metal, install and configure MetalLB with an address pool appropriate for your network. Then install the NGINX Ingress controller:

```sh
helm upgrade --install ingress-nginx ingress-nginx \
  --repo https://kubernetes.github.io/ingress-nginx \
  --namespace ingress-nginx --create-namespace

kubectl get service -n ingress-nginx ingress-nginx-controller
```

Wait for `EXTERNAL-IP` or `EXTERNAL-HOSTNAME` on the `ingress-nginx-controller` Service, then point DNS for your chosen domain to that address. If the address remains `<pending>`, the cluster has no working LoadBalancer implementation yet.

### 3. Configure the domain, TLS, and secret

Edit both host entries in `k8s/30-ingress.yaml` to your domain. Create the namespace and ConfigMap, then create the database Secret outside the repository. Do not commit credentials:

```sh
kubectl apply -f k8s/00-namespace-config.yaml

kubectl -n reservation create secret generic reservation-secrets \
  --from-literal=POSTGRES_PASSWORD='<LONG-RANDOM-PASSWORD>' \
  --dry-run=client -o yaml | kubectl apply -f -

# Optional: add Telegram settings only if the bot/webhook is configured.
kubectl -n reservation create secret generic reservation-secrets \
  --from-literal=POSTGRES_PASSWORD='<LONG-RANDOM-PASSWORD>' \
  --from-literal=TELEGRAM_BOT_TOKEN='<NEW-BOT-TOKEN>' \
  --from-literal=TELEGRAM_WEBHOOK_SECRET='<LONG-RANDOM-WEBHOOK-SECRET>' \
  --dry-run=client -o yaml | kubectl apply -f -
```

Create the TLS Secret expected by the Ingress, or configure cert-manager/your provider to create it:

```sh
kubectl -n reservation create secret tls reservation-tls \
  --cert=fullchain.pem --key=privkey.pem
```

### 4. Deploy

```sh
kubectl apply -k k8s
kubectl get all,pvc,ingress,hpa -n reservation
kubectl rollout status deployment/web -n reservation
kubectl rollout status deployment/gateway -n reservation
kubectl rollout status deployment/frontend -n reservation
kubectl get endpoints web gateway frontend -n reservation
```

The HorizontalPodAutoscalers require `metrics-server`. If their metrics show `<unknown>`, install/enable metrics-server. The database and Redis PVCs retain their data when workloads are restarted; deleting PVCs may delete the data depending on the StorageClass reclaim policy.

Check the public entry point after DNS/TLS are ready:

```sh
kubectl get service -n ingress-nginx ingress-nginx-controller
curl -I https://<YOUR-DOMAIN>/
curl -I https://<YOUR-DOMAIN>/healthz
```

For a local-only smoke test without a public LoadBalancer, port-forward the ingress controller and use the configured host header; this is not a production exposure method.

Each API pod also runs the booking-expiration worker, and every pod currently runs database migration/seeding during startup. The database uses EF migration locking, but seeding and the worker are not a dedicated singleton job; review these behaviors before scaling the API for production workloads.

### 5. Telegram webhook

After DNS and TLS are active:

```sh
curl -X POST "https://api.telegram.org/bot<NEW-BOT-TOKEN>/setWebhook" \
  -H "Content-Type: application/json" \
  -d '{"url":"https://reservation.example.com/api/telegram/webhook","secret_token":"<LONG-RANDOM-WEBHOOK-SECRET>","allowed_updates":["message","callback_query"]}'

curl "https://api.telegram.org/bot<NEW-BOT-TOKEN>/getWebhookInfo"
```

The webhook is load-balanced through NGINX Ingress to the Gateway, which forwards it to a Web API pod.
