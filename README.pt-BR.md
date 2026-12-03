<div align="center">

<img src="docs/icon.png" width="112" alt="Ícone do Hydra Display Launcher" />

# Hydra Display Launcher

**Abre o [Hydra Launcher](https://github.com/hydralauncher/hydra) em Big Picture quando o PC liga na TV — e discretamente na bandeja quando liga no monitor.**

[![build](https://github.com/Enzf4/HydraDisplayLauncher/actions/workflows/build.yml/badge.svg)](https://github.com/Enzf4/HydraDisplayLauncher/actions/workflows/build.yml)
[![release](https://img.shields.io/github/v/release/Enzf4/HydraDisplayLauncher?sort=semver)](https://github.com/Enzf4/HydraDisplayLauncher/releases/latest)
[![licença: MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-blue.svg)](LICENSE)
![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?logo=windows)

🇺🇸 [Read in English](README.md)

</div>

> [!NOTE]
> Projeto independente da comunidade. **Sem afiliação com a equipe do Hydra Launcher, nem endosso dela.**

---

## Por quê

Se o seu PC gamer está ligado numa TV e num monitor, você quer coisas diferentes no login:

| O PC liga na… | O HDL faz |
|---|---|
| 📺 **TV** (ou qualquer tela que você marcar) | Abre o Hydra **em Big Picture, com foco**, pronto para o controle |
| 🖥️ **Monitor** | Abre o Hydra **na bandeja** (ou minimizado, ou nem abre), **sem** Big Picture |

A opção "iniciar com o Windows" do próprio Hydra não distingue as duas situações. O HDL distingue.

## Recursos

- **Um `.exe` minúsculo** (~100 KB). Sem instalador obrigatório, sem runtime para instalar, nada rodando em segundo plano: ele roda no login, decide, abre o Hydra e fecha.
- **Sem privilégio de administrador.** Tudo fica em `HKCU` e nas pastas do seu usuário.
- **Espera a TV.** TVs pelo HDMI costumam aparecer alguns segundos depois do login; o HDL verifica por até 12 s (configurável) antes de decidir.
- **Foco confiável.** Contorna a proteção do Windows contra roubo de foco para o Big Picture ficar mesmo na frente, e tenta de novo se o Discord ou a Steam pegarem o foco.
- **Três regras** para quem deixa as duas telas ligadas ao mesmo tempo (veja [Regras](#regras)).
- **Lembra das telas**: dá para marcar a TV estando no monitor, se o HDL já a viu alguma vez.
- **Português (Brasil) e inglês**, tema claro e escuro.

## Requisitos

- Windows 10 (1903 ou mais novo) ou Windows 11 — o .NET Framework 4.8 já vem neles.
- [Hydra Launcher](https://github.com/hydralauncher/hydra) instalado.

## Começo rápido

1. Baixe `HDL-x.y.z-win-x64.zip` da [última release](https://github.com/Enzf4/HydraDisplayLauncher/releases/latest) e extraia o `HDL.exe`.
2. Abra o `HDL.exe`. (O SmartScreen pode avisar sobre editor desconhecido: **Mais informações → Executar assim mesmo**. O exe é compilado pelo GitHub Actions a partir deste repositório, e a release traz o checksum SHA-256.)
3. Em **Telas conectadas agora**, marque a sua TV.  
   Ela não está conectada agora? Conecte uma vez: o HDL guarda toda tela que já viu.
4. Se aparecer o aviso amarelo **"O Hydra está configurado para iniciar sozinho"**, clique em **Desativar autostart do Hydra**. Depois, nas configurações do Hydra, desligue as opções de iniciar com o sistema e de iniciar em Big Picture.
5. Clique em **Instalar** (copia o HDL para `%LOCALAPPDATA%\Programs` e liga o *Iniciar com o Windows*) e depois em **Salvar**.

Pronto. A linha **"Agora seria: …"** mostra ao vivo o que o HDL faria com as telas atuais, e **Testar agora** executa de verdade.

## Regras

| Regra | Big Picture quando… | Uso típico |
|---|---|---|
| **Tela principal é marcada** *(padrão)* | a tela que o Windows escolheu como **principal** está marcada | TV e monitor conectados ao mesmo tempo; vale a principal |
| **Qualquer tela marcada ativa** | **qualquer** tela marcada está ligada | TV usada sozinha ou espelhada |
| **Só telas marcadas ativas** | **todas** as telas ativas estão marcadas | Mais restritiva: evita Big Picture quando a TV é só a 2ª tela |

## No monitor

| Opção | Hydra fechado | Hydra já aberto |
|---|---|---|
| **Na bandeja (oculto)** *(padrão)* | `Hydra.exe --hidden` | não mexe |
| **Minimizado na barra de tarefas** | abre o Hydra e minimiza a janela | não mexe |
| **Não abrir** | nada | não mexe |

Na TV, o HDL sempre executa `Hydra.exe --big-picture`; se o Hydra já estiver aberto, a janela aberta passa para o Big Picture.

## Como funciona

```mermaid
flowchart TD
    A[Login no Windows] --> B["HKCU\…\Run: HDL.exe --startup"]
    B --> C[Carrega config.json]
    C --> D{Lê as telas ativas<br/>a cada 1 s}
    D -->|regra indica TV,<br/>2 leituras seguidas| E[Big Picture]
    D -->|12 s sem TV| F[Área de trabalho]
    E --> G["Hydra.exe --big-picture<br/>+ traz a janela para frente"]
    F --> H{Hydra já aberto?}
    H -->|não| I["Hydra.exe --hidden<br/>(ou minimizado / nada)"]
    H -->|sim| J[não mexe]
    G & I & J --> K[Grava o log e sai]
```

As telas são lidas pela API CCD do Windows (`QueryDisplayConfig`) e identificadas pelo ID de hardware do EDID (ex.: `GSM5B7F`), que não muda quando você troca de porta HDMI. Detalhes em [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Linha de comando

| Comando | O que faz | Código de saída |
|---|---|---|
| `HDL.exe` | Abre a janela de configuração | — |
| `HDL.exe --startup` | Fluxo do login (é o que a entrada do Run chama) | `0` ok · `2` sem config · `3` Hydra não encontrado · `4` falha ao iniciar o Hydra |
| `HDL.exe --dry-run` | Detecção completa (com espera), mostra a decisão, não abre nada | `0` |
| `HDL.exe --list-displays` | Mostra as telas ativas em JSON | `0` |
| `HDL.exe --force bigpicture\|desktop` | Ignora a detecção — útil num atalho na área de trabalho | igual ao `--startup` |

O HDL é um app de janela; no terminal, redirecione a saída para o shell esperar por ele:

```bat
HDL.exe --list-displays | more
```
```powershell
.\HDL.exe --dry-run | Out-String
```

## Configuração

Tudo dá para mudar pela janela. Os valores avançados ficam em `%APPDATA%\HydraDisplayLauncher\config.json`:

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
  "logLevel": "info"
}
```

| Chave | Padrão | Faixa | Significado |
|---|---|---|---|
| `initialDelayMs` | 0 | 0–30000 | Espera antes da 1ª leitura |
| `pollIntervalMs` | 1000 | 250–5000 | Intervalo entre leituras |
| `detectTimeoutMs` | 12000 | 0–60000 | Sem TV até aqui → área de trabalho |
| `stableReadings` | 2 | 1–5 | Leituras iguais seguidas exigidas para Big Picture (ignora uma TV que "pisca" por um instante) |
| `focusTimeoutMs` | 15000 | 1000–60000 | Quanto esperar pela janela do Hydra |
| `focusRetry` | true | | Traz o Big Picture para frente de novo após 3 s |
| `fastDesktop` | false | | Decide área de trabalho na hora se nenhuma tela é HDMI (desligado por padrão porque existem monitores HDMI) |
| `logLevel` | info | debug · info · warn · error | `debug` registra cada leitura de telas |

Chaves desconhecidas são ignoradas, valores fora da faixa são ajustados ao limite, e um arquivo ilegível é renomeado para `config.bad.json` e recriado com o padrão.

## Solução de problemas

O log fica em `%LOCALAPPDATA%\HydraDisplayLauncher\hdl.log` (botão **Abrir log**). Uma linha por boot diz o que foi decidido e por quê:

```
2026-12-03T08:01:12.345-03:00 INFO  decision=BigPicture reason="principal = LG TV SSCR2 (GSM5B7F), marcada como Big Picture" waited=3120ms
```

| Sintoma | Solução |
|---|---|
| No monitor, o Hydra abre numa janela normal | O autostart do próprio Hydra continua ligado, então o Hydra já estava aberto quando o HDL rodou. Use **Desativar autostart do Hydra** e desligue a opção dentro do Hydra. O log mostra um `WARN` sobre isso. |
| No monitor, o Hydra abre em Big Picture | Desligue a opção do Hydra de iniciar em Big Picture. |
| Na TV, o HDL escolheu área de trabalho | A TV acordou tarde demais: aumente **Esperar a TV** (ou `initialDelayMs`). Veja o `waited=` no log. |
| O Big Picture abre atrás de outras janelas | Procure `focus=` no log. Deixe o `focusRetry` ligado; apps que roubam o foco no startup costumam ter opção de iniciar mais tarde. |
| Dois monitores/TVs idênticos | Eles têm o mesmo ID de hardware, então o HDL os diferencia pela porta. Marque de novo depois de trocar os cabos. |
| `exit=3` no log | O HDL não achou o Hydra: escolha o `Hydra.exe` em **Procurar…** (sempre necessário na versão portátil do Hydra). |

## Desinstalar

Abra o HDL → **Desinstalar**. Ele remove a entrada do Run, o atalho do Menu Iniciar, as configurações, o log e a cópia instalada, e oferece reativar o autostart do Hydra como era antes.

## Compilando o código

Precisa do [.NET SDK 8+](https://dotnet.microsoft.com/download) (o projeto mira o .NET Framework 4.8; os assemblies de referência vêm do NuGet na compilação, então compila até no Linux/macOS).

```bash
dotnet build -c Release          # → src/HDL/bin/Release/net48/HDL.exe
dotnet test                      # testes unitários (rodam no Windows)
```

```
src/HDL/
├─ Program.cs                 leitura dos argumentos e roteamento
├─ Core/                      detecção, regras, fluxo do login, abertura/foco do Hydra, config, log
├─ Native/                    P/Invoke: API de telas (CCD), user32
└─ UI/                        janela de configuração (WinForms, montada em código)
tests/HDL.Tests/              xUnit: regras, loop de espera, localizador, registro, config, layout das structs
docs/                         arquitetura e plano de testes manuais no hardware
```

As releases são geradas pelo [GitHub Actions](.github/workflows/build.yml): uma tag `vX.Y.Z` compila, testa e publica `HDL-X.Y.Z-win-x64.zip` com o SHA-256.

## Roadmap

- **v2:** reagir à troca de tela com o PC já ligado (hot-plug).
- Outros launchers (Steam Big Picture, Playnite) — a arquitetura já permite.
- Pacote no `winget`.

## Contribuindo

Issues e pull requests são bem-vindos — veja o [CONTRIBUTING.md](CONTRIBUTING.md). Relatos de bug com o log e a saída do `--list-displays` são muito mais fáceis de resolver.

## Licença

[MIT](LICENSE). O Hydra Launcher é um projeto à parte, dos seus próprios autores.
