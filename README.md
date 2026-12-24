<img src="logo.png" width="96" alt="Logo do LeveRAM: uma pena">

# LeveRAM

Limpador de memória RAM para Windows com **modo jogo**. Pequeno, portátil, em português e de código aberto. Feito pelo **Alahor Lab**.

## O que ele faz

- **Modo jogo**: reconhece jogos da Steam, Epic, Riot, Xbox, GOG, Ubisoft, EA, Rockstar e Roblox, além de programas em tela cheia. Limpa o cache quando o jogo abre e, durante a partida, só age se faltar memória.
- **Limpeza com um clique**: esvazia o cache em espera, libera RAM dos programas e junta páginas de memória repetidas. Você escolhe na setinha.
- **Limpeza automática**, de tempos em tempos ou pelo atalho Ctrl+Alt+R.
- **Resultado honesto**: mostra a memória antes, depois e 30 segundos após cada limpeza.
- Gráfico de uso, programas que mais usam memória, modo claro e escuro.

## Como usar

1. Baixe o `LeveRAM.exe` em **Releases** e abra. Não precisa instalar.
2. Clique em **Liberar acesso**. O Windows exige administrador para limpar o cache.
3. Clique em **Deixar leve**, ou deixe o modo jogo cuidar disso.

Funciona no Windows 10 e 11. O programa ainda não tem assinatura digital, então o Windows pode mostrar um aviso na primeira vez.

## O que esperar

O cache é útil, e o Windows já o libera quando precisa. Limpar costuma ajudar quando um jogo trava porque a memória em espera encheu, principalmente em PCs com pouca RAM. O programa não aumenta a RAM nem garante mais FPS.

## Privacidade e segurança

- Não coleta nem envia dados. A única conexão é com o GitHub, para procurar versão nova, e pode ser desligada em **Opções**.
- Só atualiza quando você clica, e confere o SHA-256 do arquivo antes de trocar.
- No modo jogo, lê apenas o caminho do programa em primeiro plano. Durante um jogo reconhecido, não mexe na memória de nenhum programa.
- **Iniciar com o Windows** copia o programa para `C:\Program Files\LeveRAM` e cria uma tarefa agendada. Desligar a opção remove as duas coisas.

## Compilar

Dê dois cliques em `compilar.bat`. Ele usa o compilador do .NET Framework 4, que já vem no Windows. O código fica em `src`.

## Licença

MIT. Veja `LICENSE`.
