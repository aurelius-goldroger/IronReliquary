# Iron Reliquary — Protótipo 7v7 Grimdark Gótico (Unity 6)

Jogo de ação rápida em **terceira pessoa** para **Windows e Linux** (com arquitetura modular preparada para futuro port Android), unindo **colossos blindados de estética grimdark gótica** (15m–30m, carapaças abobadadas, ombreiras curvas, pistões hidráulicos de latão, espada-serra, Escudos Aegis hexagonais em camadas e 3 hardpoints) com a **agilidade explosiva de propulsores, dash lateral e jump-jets** inspirada em *Hawken*.

---

## Como Testar o Protótipo (Windows / Linux)

### Pré-requisitos
- **Unity Hub** + **Unity 6.3 LTS** (`6000.3.x`) ou **Unity 6.7 LTS** (`6000.7.x`) com suporte de build para Windows/Linux.
- **Git** (opcional: `git lfs install` para futuros assets binários).

### Passo a Passo Rápido
1. Clone este repositório (ou baixe o ZIP da pré-release mais recente):
   ```bash
   git clone https://github.com/aurelius-goldroger/IronReliquary.git
   ```
2. No **Unity Hub**, clique em **Add → Add project from disk** e selecione a pasta `IronReliquary`.
3. Abra o projeto na **Unity 6 LTS** e aguarde a importação inicial dos pacotes.
   - **Auto-Configuração URP:** Ao abrir o Editor, o `MvpProjectBootstrapper` detecta automaticamente a ausência de pipeline configurado, cria o `UniversalRenderPipelineAsset` (HDR, MSAA 4x, sombras suaves) e aplica em `GraphicsSettings` e `QualitySettings` — eliminando completamente o erro de materiais rosa/magenta.
4. No menu superior da Unity, clique em:
   - **`Tools → Iron Reliquary → 1. Generate 7v7 Prototype Scene`**
   *(Gera a cena `Assets/_Project/Scenes/IronSkirmish_7v7.unity` com iluminação grimdark, Post-Processing URP com Bloom/ACES, `ScriptableObject` de configuração e materiais de retenção de shader.)*
5. Aperte **Play** (`Ctrl+P`)! No menu inicial você verá seu Colosso 3D rotacionando ao vivo na *Foundry Basilica* enquanto escolhe entre **Jackal**, **Paladin** e **Cathedral**.
6. **Gerar executável Windows / Linux:**
   - **`Tools → Iron Reliquary → 2. Build Windows x64`** → `Builds/Windows/IronReliquary.exe`
   - **`Tools → Iron Reliquary → 3. Build Linux x64`** → `Builds/Linux/IronReliquary.x86_64`
   - *(Opcional)* **`Tools → Iron Reliquary → 4. Open Free Asset Store Packs (Grimdark/VFX)`** abre buscas curadas de packs gratuitos da Unity Asset Store caso queira adicionar extras.

---

## Controles (Teclado & Mouse)

| Tecla | Ação |
| :--- | :--- |
| `W / A / S / D` | Mover / Strafe direto |
| `Mouse` | Mirar (câmera 3ª pessoa instantânea + convergência nos 3 hardpoints) |
| `LMB` (Botão Esq.) | Arma do Braço Esquerdo (fogo sustentado / drena Escudos Aegis) |
| `RMB` (Botão Dir.) | Arma do Braço Direito (Plasma Solar / Lança Térmica anti-escudo / Lança Vulcânica) |
| `Q` | Salva de Carapaça / Ombro (mísseis em arco alto) |
| `E` | Habilidade Assinatura da Máquina |
| `Shift + A/D/S` ou `2x A/D` | **Dash Lateral** (propulsores estilo *Hawken*) |
| `Shift + W` | **Boost Frontal** |
| `Space` (segurar) | **Jump-Jet / Hover** (suba em pontes e plataformas da arena) |
| `R` (segurar) | **Ventilação Manual do Reator** (resfriamento acelerado) |
| `1` / `2` / `3` | Selecionar Colosso (*Jackal* / *Paladin* / *Cathedral*) no menu ou para o próximo retorno |
| `Tab` (segurar) | Placar completo **7v7** (14 unidades) |
| `Esc` | Pausar / liberar cursor |

---

## Modo MVP Atual: Iron Skirmish 7v7 (Singleplayer vs IA)

- **14 Colossos simultâneos na arena:** Você + **6 IAs aliadas** (Esquadrão Azul) vs **7 IAs inimigas** (Esquadrão Vermelho).
- **Arena Geométrica *Foundry Basilica* (360m × 360m):** 3 corredores, pilares góticos de cobertura, viadutos elevados acessíveis por Jump-Jet, props de microescala (contêineres, tanques destruídos e postes) e **3 Faróis de Reator (`ALPHA`, `BRAVO`, `CHARLIE`)**.
- **Condição de Vitória:** Primeiro time a **450 pontos** (`+10` por abate, `+2/s` por Farol controlado), **35 abates**, ou maior pontuação ao fim de **6 minutos**.
- **Trindade de Combate:**
  - **Escudos Aegis em Células (`2–4`):** Ao quebrar a última célula, o escudo colapsa por 4,5–6,5s expondo o casco.
  - **Zona Vermelha do Reator (`75%–99%`):** Concede **`+20%` de dano bônus**; atingir `100%` trava as armas por `2,5s` (você ainda pode usar Dash!).
  - **Crítico no Reator Traseiro:** Acertar um colosso pelas costas aplica dano crítico (`+25%` a `+30%`, ou ainda maior contra *Cathedral* ancorado em Baluarte).

---

## Catálogo das 3 Máquinas Jogáveis (MVP)

| Máquina | Classe / Altura | Casco / Escudo | Braço Esq. (`LMB`) | Braço Dir. (`RMB`) | Carapaça (`Q`) | Assinatura (`E`) |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **JACKAL** | Leve • 15m (pernas reversas) | `650` / `300` (2 cél.) | Retalhadora Vulcano | Plasma Solar | Enxame Micro-Míssil (6) | **Surto Pós-Combustão** |
| **PALADIN** | Médio • 22m | `1000` / `500` (3 cél.) | Autocanhão de Assalto | Lança Térmica (50% bypass) | Bateria Juízo (8) | **Expurgo de Refrigerante** |
| **CATHEDRAL** | Pesado • 30m | `1550` / `800` (4 cél.) | Autocanhões de Cerco | Lança Vulcânica (feixe) | Baterias Apocalipse (16) | **Postura Baluarte Aegis** |

---

## Arquitetura & Testes Automatizados

```text
Assets/_Project/Scripts/
├── Core/            # IronReliquary.Core (C# puro, zero dependência UnityEngine)
├── Gameplay/        # IronReliquary.Gameplay (Motor, Rig Procedural, Pool, IA 7v7, Áudio Procedural, Arena)
├── UI/              # IronReliquary.UI (HUD 7v7, marcadores flutuantes, seletor de chassi, Bootstrap)
├── Editor/          # IronReliquary.Editor (Bootstrapper 1-clique + menus de Build Win/Linux)
└── Tests/EditMode/  # Testes NUnit dentro do Unity Test Runner
tests/
└── IronReliquary.Core.Tests/  # Suíte .NET rápida executável no terminal e no GitHub Actions CI
```

Para rodar os testes da simulação pura localmente sem abrir a Unity:
```bash
dotnet run --project tests/IronReliquary.Core.Tests/IronReliquary.Core.Tests.csproj
```
