# FIAP.Hackaton.ONG.BFF

**Backend for Frontend** do app mobile da plataforma **Conexão Solidária**. Ele entrega os dashboards já prontos para a tela, a partir de um **read model próprio alimentado por eventos do RabbitMQ**, com **cache no Redis**.

```
IdentityAPI ─ doador.cadastrado ─┐
CampaignsAPI ─ campanha.* ───────┤
CampaignsAPI ─ doacao.recebida ──┼──▶ [bff.dashboard] ──▶ projeções ──▶ MongoDB ong_dashboard ──▶ agregações ──▶ Redis ──▶ App
DonationWorker ─ doacao.processada/rejeitada ┘
```

O BFF **não chama nenhuma API por HTTP**. Toda a conversa entre serviços passa pelo RabbitMQ. Por isso os dashboards continuam respondendo mesmo com outro serviço fora do ar.

## Dashboards

| Rota | Acesso | Conteúdo |
|---|---|---|
| `GET /api/dashboard/publico` | Público | Total arrecadado, doações confirmadas, doadores que contribuíram, campanhas ativas com progresso, últimas doações com nome anonimizado ("Maria S.") |
| `GET /api/dashboard/campanhas/{id}` | Público | Progresso, descrição, arrecadação diária (30 dias) e últimas doações da campanha |
| `GET /api/dashboard/gestor` | GestorONG | Indicadores (total, ticket médio, doadores, pendentes, rejeitadas, % da meta), campanhas por status, arrecadação diária, top 5 doadores, campanhas encerrando em 7 dias, últimas doações |
| `GET /api/dashboard/doador` | Doador | Total doado, campanhas apoiadas, histórico com status (**Recebida → Processada/Rejeitada**) e sugestões de campanhas |
| `GET /health`, `/metrics` | Infra | MongoDB, RabbitMQ, consumidor, Redis (degradado se cair) |

Swagger: `http://localhost:5104/swagger`.

## Read model e consistência

- **Projeções idempotentes:** cada evento faz um upsert pelo id do agregado. `doacao.recebida` usa só `$setOnInsert`, então não sobrescreve uma doação que já foi processada. O valor arrecadado da campanha usa `$max`, que é seguro mesmo com eventos fora de ordem. Eventos de campanha mais antigos que o read model são ignorados.
- **Cache-aside no Redis** (TTL de 30 s) por dashboard: `dashboard:publico`, `dashboard:gestor`, `dashboard:doador:{id}` e `dashboard:campanha:{id}`. Cada evento projetado **invalida** as chaves afetadas, então o app vê a doação confirmada na hora, sem esperar o TTL.
- **Redis fora do ar não derruba o BFF:** o cache registra um warning e a leitura vai direto ao MongoDB. O health fica `Degraded`, não `Unhealthy`.
- **Consistência eventual:** o painel do doador mostra a doação como "Em processamento" assim que a API aceita e troca para "Confirmada" quando o worker credita.

## Arquitetura

```
src/
├── ...Domain          Read models (CampanhaResumo, DoacaoResumo, DoadorResumo), eventos consumidos, contratos do store
├── ...Application     DashboardService (composição + cache-aside), ProjecaoService (aplica eventos + invalida cache)
├── ...Infrastructure  DashboardReadStore (MongoDB: upserts e agregações), Redis, consumidor RabbitMQ, métricas
├── ...Api             DashboardController, JWT, Swagger, /health, /metrics
└── ...Tests           xUnit + Moq + FluentAssertions
```

## Testes

```bash
dotnet test FIAP.Hackaton.ONG.BFF.slnx
```

- **19 testes unitários:** cache hit/miss, composição dos três dashboards, série diária no fuso de Brasília, anonimização, invalidação de cache por evento e roteamento das mensagens.
- **6 testes de integração com MongoDB real** (Testcontainers, `Integration/`): evento de campanha mais antigo não sobrescreve o read model; `doacao.recebida` atrasada não reverte uma doação já processada; `$max` no valor arrecadado com eventos fora de ordem; agregações de totais, status, ranking e apoios por doador; consultas vazias; série temporal filtrada por data e campanha.

Os testes de integração precisam de Docker: rodam sempre na CI e são ignorados localmente quando não há Docker.

## Métricas próprias

`conexao_bff_cache_total{dashboard,resultado}` (taxa de acerto do cache), `conexao_bff_projecoes_total{evento}`, `conexao_mensagens_consumidas_total` e `conexao_consumidor_ativo`.

## CI/CD

Pipeline reutilizável do Orchestration: build, testes, imagem Docker (`ghcr.io/projeto-pos-tech-fiap/conexao-bff`), scan do Trivy e promoção GitOps.
