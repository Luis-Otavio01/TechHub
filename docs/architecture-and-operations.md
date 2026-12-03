# Arquitetura e prontidão operacional

## Arquitetura atual

- ASP.NET Core MVC / .NET 10, EF Core SQL Server 10 e ASP.NET Core Identity reutilizam `ApplicationDbContext`.
- O cadastro não exige confirmação por e-mail; o login valida a senha, respeita o bloqueio por tentativas e emite o cookie de autenticação.
- Propriedades têm produtor proprietário. Talhões, equipamentos e estoque são vinculados a propriedades; catálogo de produtos e operações também guardam o ID do produtor.
- FKs compostas em `ApplicationDbContext` impedem que talhões, equipamentos, produtos, lotes e operações sejam associados entre propriedades/produtores incompatíveis.
- Drones pertencem a uma propriedade; alertas são vinculados a talhões dessa propriedade. As atribuições usam FKs compostas e índices únicos para impedir associação entre produtores e dupla atribuição ativa.
- Alertas de talhão são informados por usuários. A atribuição organiza uma vistoria manual; não aciona o equipamento, registra voo nem fornece detecção ou recomendação agronômica.
- Movimentação de estoque e confirmação de operação são coordenadas por serviços transacionais; o saldo tem `RowVersion`, e operações confirmadas não são descontadas duas vezes.
- Relacionamentos históricos usam exclusão restrita. Associações ativas de implemento são protegidas por índice filtrado único no SQL Server.
- `RelationshipDependencyChecker` consulta também FKs compostas que apontam para chaves alternativas, sem interpolar IDs nos comandos SQL.
- Não existe integração de telemetria de equipamentos nem recomendação de dose. Os mapas carregam tiles do OpenStreetMap, que recebe a região visível no navegador. A localização do dispositivo só é solicitada após ação explícita do usuário, sem rastreamento em segundo plano.

## Data Protection e rate limiting

- O fluxo atual não usa armazenamento de sessão nem cache distribuído.
- Em ambientes não-development, a aplicação recusa inicialização sem `DataProtection:KeysPath` e `DataProtection:CertificatePath`. O PFX atual precisa estar vigente e conter chave privada; instâncias em cluster devem compartilhar o key ring e as chaves do certificado. Para rotação, informe certificados antigos em `DataProtection:DecryptionCertificates`; mantenha-os disponíveis enquanto houver chaves que dependam deles.
- Rate limiting de autenticação é particionado pelo IP observado pelo servidor, por processo e por instância. A aplicação não confia automaticamente em `X-Forwarded-For`. Em topologia com proxy, configure apenas proxies explícitos e mantenha limite distribuído no gateway/WAF.
- Os headers globais adicionados são `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` e `Permissions-Policy`. Câmera e microfone são bloqueados; geolocalização é permitida somente na própria origem e após ação explícita. HSTS é enviado fora de Development.
- Não foi configurada CSP porque a validação de todas as telas/scripts locais ainda é necessária para adotar uma política sem quebrar os mapas e interações.

## Privacidade e localização

A aplicação processa dados de conta, dados cadastrais e geográficos fornecidos pelo produtor, estoque, equipamentos, manutenções e registros de operações. O uso do SMTP depende da configuração do ambiente. Os pedidos de tiles do OpenStreetMap revelam ao serviço a região exibida; a localização do dispositivo é consultada somente mediante ação do usuário no formulário.

O middleware reconhece culturas `pt-BR` e `en-US`, com `pt-BR` como padrão. A maioria das labels e mensagens permanece em português; não há tradução completa para inglês. Não declarar conformidade LGPD/GDPR com base apenas na página técnica. Antes de produção, a organização deve definir controlador, canal de contato, bases legais, retenção, compartilhamentos, backups e atendimento aos direitos dos titulares.

## Banco e migrações

Estado confirmado no LocalDB em 27/11/2026: `InitialIdentitySchema`, `AddSecureTwoFactorChallenges`, `AddProperties`, `AddFields`, `AddEquipmentManagement`, `AddAgricultureManagement` e `AddDroneAlertWorkflow` aplicadas. A última migration foi autorizada e criou somente tabelas para drones, alertas de talhões e atribuições.

O fluxo de verificação em duas etapas foi removido do login. A migration histórica `AddSecureTwoFactorChallenges` continua preservada e, se aplicada, criará uma tabela de desafios que o código atual não utiliza.

Antes de atualizar qualquer ambiente:

1. Confirme servidor e banco da connection string com o DBA.
2. No diretório `AgroVisionHub`, confirme o histórico com `dotnet tool run dotnet-ef -- migrations list`.
3. Gere e revise `migrations script --idempotent`; não execute um script não revisado.
4. Faça backup e verifique a restauração em ambiente separado.
5. Aplique a sequência pelo processo de release aprovado e registre o resultado real do banco.
6. Rode os testes de integração SQL Server após a atualização.

Não aponte o projeto para um SQL Server diferente do LocalDB para “simular” o estado consultado. Os testes atuais usam EF InMemory e não demonstram constraints SQL, concorrência, transações ou locks reais.

## Validações operacionais ainda necessárias

- Testes HTTP de cadastro sem confirmação por e-mail, login, bloqueio, recuperação e autorização no servidor.
- Testes concorrentes de estoque, associação, remoção e gravação com SQL Server real.
- Teste de failover/reinício para Data Protection e cookies de autenticação em ambiente multi-instância.
- SMTP real com destinatário controlado, TLS, remetente autorizado e tratamento de falha.
- Verificação manual do relatório CSV (incluindo compatibilidade com planilhas), da impressão para PDF no navegador e da autorização em ambiente homologado.
- Processo de exclusão/retensão de contas e procedimento de resposta a incidentes.
- Aprovação administrativa e validação do artefato assinado em ambiente sujeito a Code Integrity/App Control.

O relatório de operações oferece CSV com neutralização de fórmulas para os campos textuais e versão de impressão autenticada, limitada a 10.000 registros por geração. A criação do PDF é feita pelo navegador do usuário; não há conversor PDF no servidor.

## Equipamentos e telemetria futura

Os contratos de integração existentes são apenas pontos de extensão. Uma implementação real exige modelo e protocolo do equipamento, documentação oficial do fabricante, credenciais fornecidas pelo operador, consentimento e finalidade, homologação, política de rotação de segredos e testes de conectividade. Não cadastrar posições, horímetros ou consumo inferidos como se fossem leituras reais.
