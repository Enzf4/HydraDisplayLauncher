<p align="center">
  <img src="docs/icon.png" width="160" alt="Hydra Display Launcher">
</p>

<h1 align="center">Hydra Display Launcher</h1>

<p align="center">
  <em>Big Picture na TV. Bandeja no monitor.</em>
</p>

<p align="center">
  <a href="https://github.com/Enzf4/HydraDisplayLauncher/actions/workflows/build.yml"><img src="https://img.shields.io/github/actions/workflow/status/Enzf4/HydraDisplayLauncher/build.yml?style=flat-square&label=build" alt="Build"></a>
  <a href="https://github.com/Enzf4/HydraDisplayLauncher/releases/latest"><img src="https://img.shields.io/github/v/release/Enzf4/HydraDisplayLauncher?sort=semver&style=flat-square&color=111111&label=release" alt="Release"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-111111?style=flat-square" alt="Windows 10 | 11">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licen%C3%A7a-MIT-111111?style=flat-square" alt="Licença MIT"></a>
</p>

<p align="center">
  <sub><a href="README.md">English</a></sub>
</p>

<p align="center">
  <img src="docs/screenshot.pt-BR.png" width="716" alt="Janela de configuração do Hydra Display Launcher">
</p>

---

Um PC ligado a uma TV e a um monitor precisa de coisas diferentes no login. Na TV, o [Hydra Launcher](https://github.com/hydralauncher/hydra) deve abrir em Big Picture, na frente, pronto para o controle. No monitor, deve ficar na bandeja. A opção "iniciar com o Windows" do próprio Hydra não distingue as duas situações.

O HDL roda uma vez no login, lê quais telas estão ativas, abre o Hydra no modo correspondente e fecha. Um executável de cerca de 240 KB. Sem privilégio de administrador, sem runtime para instalar, sem processo em segundo plano. A janela de configuração está em português (Brasil) e inglês, com tema claro e escuro.

Projeto independente. Sem afiliação com a equipe do Hydra Launcher, nem endosso dela.

## Recursos

### Detecção

- Identifica as telas pelo ID de hardware do EDID, não pela porta nem pelo número da tela.
- Espera as TVs pelo HDMI que aparecem segundos depois do login, até um limite configurável.
- Três [regras](#regras) para quando a TV e o monitor ficam ligados ao mesmo tempo.
- Distingue duas telas idênticas pela porta que usam.

### Abertura

- O Big Picture abre na frente, contornando a proteção do Windows contra roubo de foco, e volta para a frente uma vez se outro app pegar o foco.
- No monitor, o Hydra inicia na bandeja, minimizado ou não inicia.
- Um Hydra já aberto passa para o Big Picture na TV e não é alterado no monitor.
- Detecta a inicialização automática do próprio Hydra, que entraria em conflito, e a desativa com um clique.

### Janela de configuração

- Mostra o que o Hydra abriria se o Windows iniciasse agora e atualiza conforme as opções mudam.
- **Testar agora** executa o fluxo do login na hora.
- Guarda as telas desligadas, então a TV não precisa estar ligada para mudar as opções dela.
- Tema claro e escuro conforme o Windows. Português (Brasil) e inglês.

### Instalação e atualizações

- Instalação por usuário. Sem privilégio de administrador, sem runtime, sem processo em segundo plano.
- Atualiza com um clique na janela de configuração, conferindo o SHA-256 publicado.
- Nunca acessa a rede no login.
- **Desinstalar** remove todos os arquivos e valores de registro que o HDL criou.

## Como funciona

1. O Windows executa `HDL.exe --startup` a partir de `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
2. O HDL lê as telas ativas a cada segundo pela API CCD do Windows (`QueryDisplayConfig`). TVs pelo HDMI costumam aparecer alguns segundos depois do login, então ele espera até 12 s.
3. Duas leituras iguais seguidas que satisfazem a [regra](#regras) resultam em Big Picture. Sem correspondência até o limite de tempo, o resultado é área de trabalho.
4. **Big Picture:** `Hydra.exe --big-picture`. A janela é trazida para a frente, contornando a proteção do Windows contra roubo de foco, e de novo 3 s depois, caso outro app (Discord, Steam) tenha pegado o foco. Se o Hydra já estiver aberto, essa janela passa para o Big Picture.
5. **Área de trabalho:** o Hydra inicia na bandeja, minimizado ou não inicia. Se já estiver aberto, não é alterado.
6. O HDL grava uma linha no log e fecha.

As telas são identificadas pelo ID de hardware do EDID (ex.: `GSM5B7F`), que não muda quando o cabo vai para outra porta. Detalhes em [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Instalação

Requer Windows 10 (1903 ou mais novo) ou Windows 11, que já incluem o .NET Framework 4.8, e o Hydra Launcher.

1. Baixe o `HDL-x.y.z-win-x64.zip` da [última release](https://github.com/Enzf4/HydraDisplayLauncher/releases/latest).
2. Extraia e execute o `HDL.exe` da pasta `HDL-x.y.z-win-x64`. O SmartScreen avisa porque o executável não tem assinatura digital: **Mais informações → Executar assim mesmo**. Toda release é compilada a partir deste repositório pelo GitHub Actions e publicada com o SHA-256.
3. Clique em **Instalar**. O HDL se copia para `%LOCALAPPDATA%\Programs\HydraDisplayLauncher\`, cria um atalho no Menu Iniciar, liga **Iniciar com o Windows** e abre a janela de configuração. Os arquivos baixados podem ser apagados depois.
4. Em **Telas**, marque a TV. Se ela estiver desligada, ligue-a com a janela aberta: a lista se atualiza e a TV fica salva a partir daí.
5. Se o HDL avisar que o Hydra inicia sozinho, clique em **Desativar autostart do Hydra**. Nas configurações do Hydra, desligue as opções de iniciar com o sistema e de iniciar em Big Picture. As duas decisões passam a ser do HDL.
6. Clique em **Salvar**.

Executado de qualquer outro lugar, o `HDL.exe` mostra apenas a tela de instalação. A configuração abre pela cópia instalada, pelo atalho do Menu Iniciar. **Testar agora** executa o fluxo do login na hora; **Abrir log** mostra o que foi decidido.

Para conferir o download:

```powershell
(Get-FileHash .\HDL-x.y.z-win-x64.zip -Algorithm SHA256).Hash
```

O resultado deve ser igual ao do arquivo `.sha256` publicado com a release.

**Atualizar:** quando sai uma versão nova, a janela de configuração avisa no topo. **Atualizar** baixa a versão da release, confere com o SHA-256 publicado, substitui o `HDL.exe` e reabre a janela. As configurações e a escolha de **Iniciar com o Windows** são mantidas. A verificação roda só quando a janela de configuração abre, nunca no login, e pode ser desligada em **Comportamento → Procurar atualizações**. Versões anteriores à 1.3.0 não verificam: atualize-as manualmente, executando o `HDL.exe` novo e clicando em **Atualizar**.

**Desinstalar:** abra o HDL e clique em **Desinstalar**. Tudo o que está na tabela abaixo é removido, e o HDL oferece reativar o autostart do próprio Hydra.

| O quê | Onde |
|---|---|
| Programa | `%LOCALAPPDATA%\Programs\HydraDisplayLauncher\HDL.exe` |
| Configurações | `%APPDATA%\HydraDisplayLauncher\config.json` |
| Log | `%LOCALAPPDATA%\HydraDisplayLauncher\hdl.log` |
| Inicialização automática | Valor `HydraDisplayLauncher` em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` |
| Atalho | Menu Iniciar → *Hydra Display Launcher* |

## Regras

A regra importa quando a TV e o monitor podem estar ligados ao mesmo tempo.

| Regra | Big Picture quando | Indicada para |
|---|---|---|
| **Quando uma TV marcada for a tela principal** (padrão) | a tela que o Windows escolheu como principal está marcada | TV e monitor conectados; a principal decide |
| **Sempre que uma TV marcada estiver ligada** | qualquer tela marcada está ligada | TV sozinha ou espelhada |
| **Só quando todas as telas ligadas forem marcadas** | todas as telas ativas estão marcadas | Mais restritiva: sem Big Picture quando a TV é segunda tela |

No monitor, o Hydra abre:

| Opção | Hydra fechado | Hydra já aberto |
|---|---|---|
| **Na bandeja (oculto)** (padrão) | `Hydra.exe --hidden` | não é alterado |
| **Minimizado na barra de tarefas** | inicia e minimiza | não é alterado |
| **Não abrir** | nada | não é alterado |

## Linha de comando

| Comando | O que faz | Código de saída |
|---|---|---|
| `HDL.exe` | Abre a janela de configuração | — |
| `HDL.exe --startup` | Fluxo do login, chamado pela entrada do Run | `0` ok · `2` sem config · `3` Hydra não encontrado · `4` falha ao iniciar o Hydra |
| `HDL.exe --dry-run` | Detecção completa, com a espera. Mostra a decisão, não abre nada | `0` |
| `HDL.exe --list-displays` | Mostra as telas ativas em JSON | `0` |
| `HDL.exe --force bigpicture\|desktop` | Ignora a detecção. Útil num atalho na área de trabalho | igual ao `--startup` |

O HDL é um aplicativo de janela. No terminal, redirecione a saída para o shell esperar por ele:

```bat
HDL.exe --list-displays | more
```
```powershell
.\HDL.exe --dry-run | Out-String
```

## Configuração

Tudo pode ser alterado pela janela. Os valores avançados ficam em `%APPDATA%\HydraDisplayLauncher\config.json`:

```json
{
  "version": 1,
  "hydraPath": "C:\\Users\\voce\\AppData\\Local\\Programs\\Hydra\\Hydra.exe",
  "rule": "PrimaryIsBigPicture",
  "desktopMode": "tray",
  "timing": {
    "initialDelayMs": 0,
    "pollIntervalMs": 1000,
    "detectTimeoutMs": 12000,
    "stableReadings": 2,
    "focusTimeoutMs": 15000,
    "focusRetry": true,
    "fastDesktop": false
  },
  "displays": [
    { "hardwareId": "GSM5B7F", "friendlyName": "LG TV SSCR2", "bigPicture": true },
    { "hardwareId": "DEL41F2", "friendlyName": "DELL U2422H", "bigPicture": false }
  ],
  "logLevel": "info",
  "checkForUpdates": true
}
```

| Chave | Padrão | Faixa | Significado |
|---|---|---|---|
| `initialDelayMs` | 0 | 0–30000 | Espera antes da primeira leitura |
| `pollIntervalMs` | 1000 | 250–5000 | Intervalo entre leituras |
| `detectTimeoutMs` | 12000 | 0–60000 | Sem TV até aqui, o resultado é área de trabalho |
| `stableReadings` | 2 | 1–5 | Leituras iguais seguidas exigidas para Big Picture. Filtra uma TV que liga por um instante |
| `focusTimeoutMs` | 15000 | 1000–60000 | Tempo de espera pela janela do Hydra |
| `focusRetry` | true | | Traz o Big Picture para a frente de novo após 3 s |
| `fastDesktop` | false | | Decide área de trabalho na hora se nenhuma tela é HDMI. Desligado por padrão porque existem monitores HDMI |
| `logLevel` | info | debug · info · warn · error | `debug` registra cada leitura de telas |
| `checkForUpdates` | true | | Consulta o GitHub por uma versão nova quando a janela de configuração abre |

Chaves desconhecidas são ignoradas. Valores fora da faixa são ajustados ao limite. Um arquivo ilegível é renomeado para `config.bad.json` e recriado com os valores padrão.

## Solução de problemas

O log registra uma linha por boot com a decisão e o motivo:

```
2026-12-03T08:01:12.345-03:00 INFO  decision=BigPicture reason="principal = LG TV SSCR2 (GSM5B7F), marcada como Big Picture" waited=3120ms
```

| Sintoma | Causa e solução |
|---|---|
| **Instalar** ou **Atualizar** falha com "não foi possível copiar o HDL" | A cópia instalada está aberta. Feche-a e tente de novo. |
| No monitor, o Hydra abre numa janela normal | O autostart do próprio Hydra continua ligado, então o Hydra já estava aberto quando o HDL rodou. Use **Desativar autostart do Hydra** e desligue a opção no Hydra. O log mostra um `WARN`. |
| No monitor, o Hydra abre em Big Picture | A opção do Hydra de iniciar em Big Picture está ligada. Desligue-a. |
| Na TV, o HDL escolheu área de trabalho | A TV apareceu depois do limite de tempo. Confira o `waited=` no log e aumente **Esperar a TV** ou `initialDelayMs`. |
| O Big Picture abre atrás de outras janelas | Confira o `focus=` no log. Mantenha o `focusRetry` ligado ou atrase o app de inicialização que pega o foco. |
| Duas telas idênticas | Elas têm o mesmo ID de hardware, então o HDL as diferencia pela porta. Marque de novo depois de trocar os cabos. |
| **Atualizar** falha | O GitHub não respondeu, ou o download não conferiu com o checksum publicado. O HDL não é alterado. Responda **Sim** para abrir a página da release e atualizar manualmente. |
| `exit=3` no log | O Hydra não foi encontrado. Selecione o `Hydra.exe` em **Alterar…**. Sempre necessário no Hydra portátil. |

## Compilação

Requer o [.NET SDK 8+](https://dotnet.microsoft.com/download). O projeto mira o .NET Framework 4.8; os assemblies de referência vêm do NuGet, então também compila no Linux e no macOS.

```bash
dotnet build -c Release    # src/HDL/bin/Release/net48/HDL.exe
dotnet test                # testes unitários, rodam no Windows
```

```
src/HDL/
├─ Program.cs     leitura dos argumentos e roteamento
├─ Core/          detecção, regras, fluxo do login, abertura e foco do Hydra, config, log
├─ Native/        P/Invoke: API de telas (CCD), user32
└─ UI/            janela de configuração (WinForms, montada em código)
tests/HDL.Tests/  xUnit: regras, loop de espera, localizador, registro, config, layout das structs
docs/             arquitetura, plano de testes manuais no hardware, imagens
```

Uma tag `vX.Y.Z` faz o [GitHub Actions](.github/workflows/build.yml) compilar, testar e publicar `HDL-X.Y.Z-win-x64.zip` com o SHA-256.

## Contribuição

Veja o [CONTRIBUTING.md](CONTRIBUTING.md). Relatos de bug devem incluir o log e a saída do `--list-displays`.

## Licença

[MIT](LICENSE). O Hydra Launcher é um projeto à parte, dos seus próprios autores.
