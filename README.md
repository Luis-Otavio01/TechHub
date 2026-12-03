# Agro Vision Hub

Aplicação ASP.NET Core MVC em .NET 10 para gestão agrícola por produtor. A interface atual está em português; a cultura padrão é `pt-BR`, com suporte de cultura `en-US` para formatação. As traduções de conteúdo para inglês ainda não foram implementadas.

Os módulos incluem propriedades e talhões, frota e estoque, operações agrícolas, mapas, cadastro de drones e alertas de talhões informados manualmente. A atribuição de um drone organiza uma vistoria; não controla voo, não recebe telemetria nem detecta ocorrências automaticamente.

## Projetos

- `AgroVisionHub/`: aplicação MVC, Identity, EF Core e migrations.
- `AgroVisionHub.Tests/`: testes de domínio, validação e isolamento usando EF Core InMemory. Esses testes não substituem validação HTTP ou concorrência real no SQL Server.

## Construir e testar

Execute na raiz do repositório, em ambiente autorizado:

```powershell
dotnet restore .\AgroVisionHub\AgroVisionHub.csproj
dotnet build .\AgroVisionHub\AgroVisionHub.csproj --no-restore
dotnet test .\AgroVisionHub.Tests\AgroVisionHub.Tests.csproj
dotnet list .\AgroVisionHub\AgroVisionHub.csproj package --vulnerable --include-transitive
```

O manifesto local de ferramentas está em `AgroVisionHub/dotnet-tools.json` e fixa `dotnet-ef` na versão 10.0.0. Restaure-o a partir da raiz e execute o EF CLI com o diretório do projeto como diretório atual:

```powershell
dotnet tool restore --tool-manifest .\AgroVisionHub\dotnet-tools.json
Set-Location .\AgroVisionHub
dotnet tool run dotnet-ef -- migrations list --project .\AgroVisionHub.csproj --startup-project .\AgroVisionHub.csproj
dotnet tool run dotnet-ef -- migrations has-pending-model-changes --project .\AgroVisionHub.csproj --startup-project .\AgroVisionHub.csproj
```

Não execute `database update` automaticamente na inicialização. Antes de aplicar migrations, confira a origem da connection string, faça backup verificável e obtenha aprovação do responsável pelo banco. Para inspecionar sem aplicar, gere um script idempotente em `obj` e revise o SQL:

```powershell
dotnet tool run dotnet-ef -- migrations script --idempotent --output .\obj\migrations-review.sql --project .\AgroVisionHub.csproj --startup-project .\AgroVisionHub.csproj
```

## Configuração por ambiente

`appsettings.Development.json` contém somente a connection string LocalDB e a URL local. Não use LocalDB em produção. Para produção, defina os valores por um provedor de segredos do ambiente de hospedagem; não comite connection strings, credenciais SMTP ou chaves de Data Protection.

As variáveis abaixo usam a convenção de configuração do ASP.NET Core:

| Variável | Finalidade |
|---|---|
| `ConnectionStrings__DefaultConnection` | Connection string de SQL Server. Use TLS e validação normal do certificado; não habilite `TrustServerCertificate` em produção. |
| `Application__PublicBaseUrl` | URL HTTPS pública usada nos links de recuperação de senha. |
| `Email__Smtp__Host`, `Email__Smtp__Port`, `Email__Smtp__EnableSsl` | Servidor SMTP e transporte TLS. |
| `Email__Smtp__Username`, `Email__Smtp__Password` | Credenciais SMTP, fornecidas pelo gerenciador de segredos. |
| `Email__Smtp__FromAddress`, `Email__Smtp__FromName` | Remetente autorizado do sistema. |
| `DataProtection__KeysPath` | Diretório persistente para o key ring fora de Development. Em várias instâncias, todas devem compartilhar o mesmo armazenamento protegido. |
| `DataProtection__CertificatePath`, `DataProtection__CertificatePassword` | PFX corporativo aprovado para criptografar o key ring; a senha vem do cofre. Instâncias devem ter o mesmo certificado/chave privada. |
| `DataProtection__DecryptionCertificates__0__Path`, `DataProtection__DecryptionCertificates__0__Password` | Opcional: PFXs antigos, somente durante rotação, para descriptografar chaves já existentes. |

O login não usa sessão distribuída nem requer tabela de cache de sessão. O key ring do Data Protection exige um diretório persistente e um PFX vigente com chave privada para proteger as chaves em repouso. Restrinja ACLs dos dois artefatos. Na rotação, informe os PFXs anteriores em `DataProtection:DecryptionCertificates` até que nenhuma chave retida dependa deles; não os remova antes disso.

Veja [`appsettings.example.json`](./AgroVisionHub/appsettings.example.json) para a estrutura sem credenciais. O cadastro não depende de SMTP nem envia confirmação por e-mail. SMTP é usado somente para recuperação de senha; sua ausência ou falha não é tratada como envio bem-sucedido, e as falhas são registradas sem revelar publicamente se o e-mail existe.

## Banco e migrations

Estado confirmado no LocalDB em **27/11/2026**:

| Migration | Estado |
|---|---|
| `InitialIdentitySchema` | Aplicada |
| `AddSecureTwoFactorChallenges` | Aplicada |
| `AddProperties` | Aplicada |
| `AddFields` | Aplicada |
| `AddEquipmentManagement` | Aplicada |
| `AddAgricultureManagement` | Aplicada |
| `AddDroneAlertWorkflow` | Aplicada |

`AddDroneAlertWorkflow` foi aplicada ao LocalDB após autorização explícita e criou somente as tabelas de drones, alertas e atribuições. Confirme o estado no ambiente de destino antes de qualquer implantação. A aplicação não cria nem atualiza o esquema automaticamente.

O fluxo de verificação em duas etapas foi removido do login. A migration histórica `AddSecureTwoFactorChallenges` foi preservada sem alterações; se aplicada, sua tabela de desafios permanecerá sem uso pelo código atual.

## Segurança e limitações operacionais

- As consultas e mutações dos módulos agrícolas, drones e alertas são escopadas pelo produtor autenticado; as chaves estrangeiras compostas também restringem relações entre propriedades/produtores.
- Exclusões de registros com histórico são recusadas; as FKs usam restrição de exclusão. Associações ativas têm índice único filtrado no SQL Server.
- Login, cadastro e recuperação têm limites por endereço IP em cada instância, além do bloqueio de senha do Identity. O cadastro e o login não exigem confirmação de e-mail. Atrás de proxy, configure encaminhamento de IP apenas para proxies confiáveis ou aplique rate limiting distribuído no gateway/WAF.
- O middleware define headers contra MIME sniffing, framing, referrer leakage e permissões de sensores. Câmera e microfone são bloqueados; geolocalização é limitada à própria origem e depende de ação explícita do usuário. A política corporativa de Code Integrity/App Control não deve ser desativada ou contornada.
- Os mapas usam tiles do OpenStreetMap; o serviço recebe a região visível no navegador. A localização do dispositivo só é solicitada após ação explícita no formulário, sem rastreamento em segundo plano. Alertas de talhões são registros manuais; atribuir um drone não envia comandos ou confirma um voo.
- O relatório de operações pode ser exportado em CSV e possui uma versão de impressão autenticada que permite usar “Salvar como PDF” no navegador. Não há geração de PDF no servidor.
- A página de privacidade é uma descrição técnica preliminar, não uma declaração de conformidade. A organização operadora deve definir controlador, bases legais, retenção, canal de atendimento, provedores e procedimento de exclusão antes de produção.
- Qualquer biblioteca de geração PDF no servidor deve passar por avaliação técnica e de licença antes de ser adicionada.

## Publicação e aprovação de Code Integrity

1. Restaure, construa, teste e publique em uma máquina/agent autorizado pela organização.
2. Se a política exigir assinatura, use o certificado corporativo aprovado no processo oficial de release; não altere Smart App Control, WDAC, Code Integrity ou políticas locais.
3. Peça à equipe administradora para validar o evento de bloqueio (incluindo o hash e o caminho do artefato) e aprovar a regra de publisher/artefato adequada.
4. Verifique a assinatura do artefato assinado com `Get-AuthenticodeSignature <arquivo>` e, quando aplicável, `signtool verify /pa /v <arquivo>`. A aprovação efetiva da política pertence à equipe administradora.
5. Valide autenticação, SMTP, Data Protection, concorrência e migrations no ambiente homologado antes da produção.

Não há testes HTTP/autenticação ponta a ponta nem teste de concorrência contra SQL Server documentados como aprovados nesta etapa. Os testes InMemory não verificam locks, isolamento transacional, índices filtrados ou RowVersion do provedor SQL Server.
