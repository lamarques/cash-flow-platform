# ADR-0008: OAuth 2.0 e JWT, com Keycloak no ambiente local

Status: Aceito (DA-08). Direcionamento homologado por Rogério Lamarques em 29/12/2026; implementação homologada em 30/12/2026, conforme o [registro de homologação](../validacao-manual.md).

## Contexto

O isolamento exige saber quem acessa (RNF-005, RNF-009). A plataforma não gerencia comerciantes (RN-019).

## Decisão

Os serviços só validam credenciais JWT. O provedor é externo. No ambiente local, é o Keycloak, com comerciantes de exemplo. São responsabilidades distintas: autenticação do comerciante, autorização por permissão, isolamento por `comerciante_id` e credencial própria entre serviços. Acesso a lançamento alheio responde 404.

## Alternativas

- **Chave fixa por comerciante:** sem expiração, e a plataforma guardaria segredos.
- **Emissão própria:** a plataforma passaria a cuidar de senhas, o que a [orientação da Microsoft](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication) desaconselha fora de testes.

## Consequências

- (+) Nenhum código de autenticação próprio. Trocar de provedor é configuração.
- (−) Um contêiner de cerca de 830 MB no ambiente local.
- (−) No exemplo, cada comerciante usa `client_credentials`. O login de pessoas virá com a interface.
