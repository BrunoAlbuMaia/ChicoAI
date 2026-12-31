<div align="center">

<img src="docs/chico.svg" alt="O Chico: uma pílula preta com dois olhos claros" width="480">

# ChicoAI

Um personagem com dois olhos que flutua no topo da tela do Windows.

**[⬇ Baixar a versão mais recente](https://github.com/BrunoAlbuMaia/ChicoAI/releases/latest)** · [Todas as versões](https://github.com/BrunoAlbuMaia/ChicoAI/releases)

</div>

> [!NOTE]
> O Chico está em desenvolvimento. O chat responde com frases de exemplo, sem IA, e a voz só abre apps. O tradutor funciona, mas precisa da [ChicoAPI](https://github.com/BrunoAlbuMaia/ChicoAPI), no mesmo computador ou em um servidor seu, e o instalador ainda não a traz.

## O que ele já faz

- Segue o mouse com os olhos, pisca e dorme quando fica sem uso.
- Cresce ao ser clicado e mostra o chat, o microfone, o tradutor e as configurações.
- Traduz textos entre português e inglês, com a ChicoAPI ligada.
- Troca pelo inglês o que você escreveu em outro programa, como o Teams, sem copiar nem colar.
- Lembra você do que marcar, na hora certa, com som e sem tirar o teclado do que você está fazendo.
- Deixa escolher o endereço e o token da ChicoAPI.
- Traduz com IA, se você informar a sua chave da OpenAI.
- Mostra quanto a IA gastou no mês e deixa mudar o limite.
- Abre um app quando você pede falando, como em "Abre a calculadora", sem precisar de internet.
- Abre os seus apps favoritos pelo teclado, com os ícones de verdade.
- Pode ser arrastado pela tela.
- Tem um painel para mudar o tamanho, a distância do topo, o tempo até dormir e mais.
- Fica perto do relógio, sem ocupar a barra de tarefas.
- Pode abrir junto com o Windows.
- Mostra quanto está usando de memória e processador.

## Instalar

**Precisa de:** Windows 10 ou 11, de 64 bits. Não precisa instalar mais nada nem ter senha de administrador.

1. Abra a [versão mais recente](https://github.com/BrunoAlbuMaia/ChicoAI/releases/latest) e baixe o `ChicoAI-Instalador.exe`.
2. Abra o arquivo e siga as telas: **Avançar**, **Avançar**, **Instalar**, **Concluir**.

**Apareceu "O Windows protegeu o computador"?** O instalador ainda não tem assinatura digital. Se você baixou desta página, clique em **Mais informações** e depois em **Executar assim mesmo**.

**Atualizar:** instale a versão nova por cima. Suas configurações continuam.

**Desinstalar:** em Configurações do Windows, Aplicativos, Aplicativos instalados, procure por ChicoAI.

## Usar

| Para | Faça |
|---|---|
| Mostrar as opções | Clique no Chico |
| Abrir ou fechar as configurações | `Alt+S` em qualquer programa, ou a engrenagem |
| Abrir ou fechar o chat | `Alt+C` em qualquer programa, ou o balão |
| Abrir ou fechar o tradutor | `Alt+T` em qualquer programa, ou o botão ao lado da engrenagem |
| Trocar pelo inglês o que você escreveu | Selecione o texto, em qualquer programa, e aperte `Alt+E`. Confira antes de enviar. `Ctrl+Z` desfaz na maioria dos programas |
| Entender um texto em inglês | Selecione o texto, em qualquer programa, e aperte `Alt+P`. A tradução aparece no Chico |
| Abrir um app falando | `Alt+V` em qualquer programa, ou o microfone. Com os olhos verdes, diga "Abre a calculadora" |
| Desistir de falar | `Alt+V` de novo ou `Esc` |
| Abrir um app favorito | `Alt+B` em qualquer programa, algumas letras e `Enter` |
| Escolher os favoritos | Na busca, clique em **Adicionar**. Para tirar um, botão direito nele |
| Criar, ver ou apagar lembretes | `Alt+L` em qualquer programa |
| Responder a um lembrete | Clique em **Concluir** ou **Adiar 10 min**. Sem resposta, os olhos ficam vermelhos: clique neles para reabrir |
| Ver todos os atalhos | Configurações, **Atalhos** |
| Saber o que uma opção faz | Nas configurações, passe o mouse no **?** ao lado dela |
| Desligar o som dos lembretes | Configurações, **Geral** |
| Enviar no chat ou quebrar a linha | `Enter` ou `Shift+Enter` |
| Inverter os idiomas | Clique nas setas entre eles |
| Usar a ChicoAPI de um servidor | Configurações, **Conexão**: informe o endereço, com `https://`, e o token |
| Traduzir com IA | Configurações, **Conexão**: informe a sua [chave da OpenAI](https://platform.openai.com/api-keys). O uso é cobrado na sua conta |
| Ver os gastos com IA ou mudar o limite do mês | Configurações, **Gastos com IA**. Os valores são estimados, em dólar |
| Recolher | Aperte `Esc` ou clique nos olhos |
| Mudar de lugar | Arraste o Chico |
| Esconder ou mostrar | Use o ícone perto do relógio |
| Encerrar | Botão direito no Chico e **Sair** |

## Privacidade

O microfone só abre quando você aperta `Alt+V` ou o botão dele, e fecha quando você para de falar, ou em 10 segundos. A sua voz é entendida no próprio computador: nada é gravado nem enviado.

O que você escreve no tradutor, ou seleciona e traduz com `Alt+E` e `Alt+P`, vai só para a ChicoAPI e não é gravado pelo Chico. Ela começa no seu próprio computador, e nada sai pela internet. Se você informar o endereço de um servidor em **Conexão**, o texto passa a ir para ele, sempre por HTTPS.

Se você informar uma chave da OpenAI, o texto e a chave passam pela ChicoAPI, que envia o texto à OpenAI. A ChicoAPI não guarda nenhum dos dois, só quanto cada uso gastou e o limite que você escolheu. Sem a chave, nada vai para a OpenAI. Lembre disso ao traduzir conversas de trabalho.

O Chico só lê um texto selecionado quando você aperta um desses dois atalhos. Para isso, ele copia o texto e depois devolve o que estava na área de transferência. Com o histórico do Windows (`Win+V`) ligado, o texto original pode aparecer nele.

As configurações, os lembretes e os apps favoritos ficam só no seu computador, em `%LocalAppData%\ChicoAI`. O token e a chave ficam criptografados pelo Windows; o resto, não.

Os lembretes só avisam com o computador ligado e o Chico aberto. Os que vencerem antes disso avisam quando ele abrir.

## Para quem programa

Feito em C# com WPF e .NET 11, no padrão MVVM. Só funciona em Windows.

| Pasta | O que tem |
|---|---|
| `ChicoAI.App` | O programa |
| `ChicoAI.Tests` | Os testes automáticos |
| `Installer` | O que gera o instalador |

Com o [SDK do .NET 11](https://dotnet.microsoft.com/download):

```powershell
git clone https://github.com/BrunoAlbuMaia/ChicoAI.git
cd ChicoAI
dotnet run --project ChicoAI.App
dotnet test
```

Para gerar o instalador, com o [Inno Setup 6](https://jrsoftware.org/isinfo.php):

```powershell
winget install JRSoftware.InnoSetup
powershell -ExecutionPolicy Bypass -File Installer\build.ps1
```

Ele fica em `Installer\output\ChicoAI-Instalador.exe`.

### Lançar uma versão

O GitHub testa cada envio e publica as versões sozinho. Com o Git Flow:

1. `git flow release start 0.9.0`
2. Mude `<Version>` para `0.9.0` no `ChicoAI.App.csproj` e faça o commit.
3. `git flow release finish 0.9.0`
4. `git push origin main develop v0.9.0`

Quando a tag chega, o instalador é gerado e aparece em [Releases](https://github.com/BrunoAlbuMaia/ChicoAI/releases).

## Créditos

A voz usa o [TinyASR](https://github.com/dkaraush/tinyasr), com licença Apache 2.0, e o [Silero VAD](https://github.com/snakers4/silero-vad), com licença MIT. As licenças vão junto na instalação, na pasta `Voz`.

## Autor

Feito por [BrunoAlbuMaia](https://github.com/BrunoAlbuMaia).
