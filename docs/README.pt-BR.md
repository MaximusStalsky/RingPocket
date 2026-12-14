# RingPocket

[English](../README.md) · [Русский](README.ru.md) · [Español](README.es.md) · [Português (Brasil)](README.pt-BR.md) · [Deutsch](README.de.md) · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)

O RingPocket organiza atalhos em grupos radiais na área de trabalho do Windows 11 x64. Segure o centro, aponte para um aplicativo e solte para abri-lo. Os grupos podem ficar em monitores diferentes.

## Instalação e uso

Baixe a [versão mais recente](https://github.com/MaximusStalsky/RingPocket/releases/latest). Execute o Setup EXE para instalar para o usuário atual, ou extraia o ZIP e abra `RingPocket.exe` pelo Explorador. Clique duas vezes em RP na área de notificação para mostrar os grupos ou criar o primeiro. O instalador adiciona um comando ao menu de contexto da área de trabalho em «Mostrar mais opções». Arraste um atalho `.lnk` ou `.url` até o centro. Segure o centro, aponte para o ícone e solte; volte ao centro ou pressione Esc para cancelar.

O aplicativo e o instalador oferecem inglês, russo, espanhol, português do Brasil, alemão, chinês simplificado e japonês. A primeira tela usa inglês por padrão. Altere o idioma do aplicativo em **Configurações → Idioma**, sem reiniciar.

Ctrl + arrastar o centro move um grupo entre monitores. O menu de contexto permite mudar nome, estilo e ícone PNG/ICO. No modo de edição, arraste os ícones para reordenar e use a roda do mouse para trocar de página. Para devolver um atalho à área de trabalho, arraste-o para fora do grupo; Esc cancela.

Por padrão os atalhos são copiados. Nas configurações, é possível ativar a transferência da área de trabalho pessoal: o original só é removido após salvar o grupo e verificar a cópia. Atalhos da área de trabalho pública permanecem. Grupos, posições e cópias ficam em `%LOCALAPPDATA%\Orbit`; faça backup da pasta inteira. Argumentos e diretórios de trabalho são preservados. Em caso de nomes iguais, um número é acrescentado; a organização automática do Windows pode alterar a posição. A desinstalação remove a integração com o Explorador e preserva os grupos.

Nas configurações, ative **Alinhar o centro dos grupos à grade de ícones da área de trabalho**. Ao criar um grupo ou soltá-lo após arrastá-lo com Ctrl, o centro ocupa a célula livre mais próxima no monitor de destino. Essa opção vem desativada.

Os grupos fechados ficam atrás das janelas dos aplicativos. Mantenha o centro pressionado ou escolha **Editar** para exibir o grupo inteiro sobre as janelas. O RingPocket salva o monitor e a posição de cada grupo para restaurá-los mesmo que o Windows altere a numeração das telas.

## Atualizar o RingPocket

Baixe o **instalador EXE** da [versão mais recente](https://github.com/MaximusStalsky/RingPocket/releases/latest) e execute-o na mesma conta do Windows para atualizar a instalação existente. Os grupos continuam nas mesmas posições em cada monitor, e os atalhos de cada grupo mantêm a ordem que você definiu.

## Compilação e projeto

Execute `./build.ps1` no Windows PowerShell. Veja o [guia de compilação](https://github.com/MaximusStalsky/RingPocket/blob/main/docs/BUILD.md), os testes e o [histórico](https://github.com/MaximusStalsky/RingPocket/blob/main/CHANGELOG.md). As somas SHA-256 acompanham cada versão. Conceito e manutenção: [MaximusStalsky](https://github.com/MaximusStalsky). Issues e pull requests são bem-vindos. Licença [GPL-3.0-only](../LICENSE), © 2026 MaximusStalsky.
