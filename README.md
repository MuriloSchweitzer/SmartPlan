# SmartPlan

Sistema de tarefas, prioridades, disponibilidade e agenda semanal.

## Versão web publicada

- Interface: React 19, JavaScript, HTML e CSS, compilada com Vite.
- Frontend em produção: https://smartplan-beta.vercel.app
- API de produção: Node.js, Express, `pg`, Zod e função serverless na Netlify.
- Persistência: PostgreSQL gerenciado, acessado exclusivamente pela API.
- A Vercel encaminha `/api/*` para a Netlify. A API C# da pasta `backend` é uma alternativa anterior e não é a API usada pelo site publicado.

## Estrutura

```
frontend/                  interface da versão web atual
api/                       API Node.js usada em produção
shared/                    planejamento compartilhado entre interface e API
netlify/functions/         adaptador serverless da API
netlify/database/          migração SQL do PostgreSQL
reference/desktop-csharp/  modelos, serviços e dados da versão acadêmica WPF
backend/                   implementação alternativa ASP.NET anterior, preservada
```

A referência C# preserva exemplos de abstração, encapsulamento, herança,
polimorfismo e interfaces da origem acadêmica. Não representa o runtime web atual.

## Executar localmente

Requisitos: Node.js 24, npm e PostgreSQL local. Não utilize credenciais de produção.

1. `npm ci`
2. Copie `api/.env.example` para `api/.env` e preencha as configurações locais.
3. Copie `frontend/.env.example` para `frontend/.env`.
4. Crie o banco PostgreSQL local informado em `DATABASE_URL`.
5. `npm run db:migrate`
6. `npm run dev`

`npm test`, `npm run lint` e `npm run build` verificam regras, código e compilação.
A prévia `http://localhost:5173/?preview` usa dados fictícios e não persiste no banco.

## Regras atuais

- Criticidade e impacto: Baixo, Médio e Alto, representados por 1, 3 e 5.
- Valores antigos 2 e 4 permanecem ao editar outros campos; mudar o nível grava um dos três valores atuais.
- Categoria é a única classificação escolhida no editor. `context` é opcional no contrato e a coluna antiga é preservada por compatibilidade.
- Prioridade: 40% criticidade, 40% urgência derivada do prazo e 20% impacto.
- Planejamento e capacidade usam `shared/planning.js`, respeitando prazos, disponibilidade futura, execução acumulada e reservas existentes.
- Reservas manuais não são duplicadas. Tarefas flexíveis podem ser divididas em blocos a partir de um minuto.
- Alterações em tarefas, disponibilidade e histórico pelo aplicativo replanejam a semana selecionada. Se o recálculo falhar, a alteração permanece salva e a interface solicita nova tentativa.
- Troca de senha exige a senha atual e invalida tokens anteriores. O dispositivo que efetuou a troca recebe um token renovado.

## Hospedagem

Na Netlify: configurar `JWT_SECRET`, `FRONTEND_URL` e a conexão PostgreSQL no ambiente de produção. Não versionar valores secretos. `netlify.toml` compila a interface e inclui a função `api`.

Na Vercel: compilar com `VITE_API_URL=/api` e configurar o encaminhamento para a API da Netlify. Configuração de referência em `deploy/vercel-output-config.json`.

## Limites conhecidos

- Disponibilidade semanal recorrente, sem feriados ou exceções por data.
- Alerta cobre a semana selecionada; não garante todo o horizonte futuro.
- Distribuição por heurística de prioridade, sem garantia de solução ótima global.
- Dependência de dois provedores e de conexão com a internet.
- Coluna legada de contexto preservada no banco.
- Cliente PostgreSQL usa TLS em produção com verificação do certificado desativada. Revisar a cadeia de confiança do provedor antes de habilitar verificação estrita; o ajuste exige validação específica do ambiente.

Equipe: Leandro Barreto, Murilo Schweitzer, Tamiris Binow e Vitor Assis. SI4N, POOII.
