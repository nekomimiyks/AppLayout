# AppLayout

[日本語](README.md) · [English](README.en.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [한국어](README.ko.md) · [Español](README.es.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · **Português (Brasil)**

O AppLayout salva a posição e o tamanho das janelas do Windows e restaura o layout salvo. O aplicativo oferece suporte a vários monitores e a janelas maximizadas.

Em “Sobre o aplicativo”, você pode avaliar o aplicativo na Microsoft Store e sugerir recursos ou relatar erros no GitHub.

## Download

[Baixar a versão mais recente no GitHub Releases](https://github.com/nekomimiyks/AppLayout/releases/latest)

Execute `AppLayout-Setup.exe` e abra o AppLayout pelo menu Iniciar. Faça backup e restaure as configurações com um arquivo JSON.
O instalador pode criar um atalho na área de trabalho. Ative a verificação automática de atualizações nas configurações para receber avisos sobre novas versões no GitHub. O botão de atualização abre o instalador.

## Primeiros passos

1. Mova e redimensione a janela que você deseja salvar.
2. Ative a linha correspondente (**ON**) no AppLayout para salvar o layout.
3. Clique em **Aplicar layout** para restaurar a disposição salva. Mantenha **Ativar layouts** ligado para restaurá-la automaticamente.

Desative a linha (**OFF**) para remover o layout salvo. Use **Editar** para ajustar as coordenadas ou a regra de correspondência e selecione **Abrir configurações** para escolher o idioma.

Salve layouts separados para cada configuração de telas. Depois de conectar ou desconectar um monitor, aguarde a atualização da configuração, organize as janelas e ative as linhas correspondentes. Ao voltar à mesma configuração, o AppLayout seleciona os layouts salvos. O backup inclui todas as configurações. Os layouts anteriores são associados à primeira configuração detectada após a atualização.

Ao editar um layout, digite o caminho de inicialização ou selecione um arquivo EXE em Procurar. Se o aplicativo em execução usar outro caminho, você poderá usar o caminho atual. Confirme para salvar. Ao entrar no Windows, o AppLayout posiciona primeiro as janelas abertas. Cerca de 10 segundos após a primeira verificação, inicia os aplicativos registrados que ainda não estão em execução.

Ao iniciar, o AppLayout restaura uma única vez a posição e o tamanho das janelas cadastradas que estão minimizadas. Para evitar isso, ative “Manter minimizadas” nas configurações. As janelas minimizadas depois continuarão minimizadas.

## Grade

Organize os aplicativos em uma grade de até 18 linhas e 18 colunas. Ao abrir a Grade após reiniciar, você verá os aplicativos salvos em cada monitor.

![Grade](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/pt/split.png)

1. Abra Grade na janela principal ou na área de notificação. Use Ctrl + Alt + Z para abrir a grade com o aplicativo ativo selecionado.
2. Escolha o monitor, o número de linhas à esquerda e o de colunas embaixo. Duas linhas e quatro colunas criam oito áreas.
3. Arraste de dentro de uma célula até as vizinhas para mesclá-las. Arraste um aplicativo da lista para uma área e a janela se moverá imediatamente.
4. As divisórias começam bloqueadas. Ative Mover divisórias para ajustar a largura e a altura com o mouse.
5. Selecione um aplicativo na lista à esquerda para destacar a área correspondente sem mover a janela.
6. Para reduzir uma área unida, arraste sobre as células que deseja manter. Na imagem, arraste a borda direita do editor de código para a esquerda da linha pontilhada para manter apenas a célula esquerda.
7. Mova o aplicativo para outra área ou escolha Desvincular. A área vazia volta a exibir as células originais. O aplicativo continua registrado na janela principal.
8. Escolha Posicionar e salvar. Se nenhum aplicativo estiver registrado, você também pode usar Posicionar uma vez. Ctrl + Z desfaz a última edição e Esc restaura a disposição original.

## Backup e restauração das configurações

No PC antigo, abra as configurações e faça um backup em JSON. Copie o arquivo para o novo PC e selecione **Restaurar backup**. Confira os monitores antes de reativar o layout automático.

## Capturas de tela

![Janela principal no modo escuro](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/pt/main-dark.png)

![Janela principal no modo claro](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/pt/main-light.png)

![Configurações e backup](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/pt/settings-backup.png)

No canto inferior direito, abra Sobre o AppLayout para ver a versão em uso e os links para os aplicativos publicados. Se o aplicativo Microsoft Store não puder ser aberto, o link abrirá no navegador padrão.


## Compilar a partir do código-fonte

Execute o comando a seguir no PowerShell do Windows. O compilador do .NET Framework do Windows gera `AppLayout.exe`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## Licença

[MIT License](LICENSE) · [Política de privacidade](docs/PRIVACY.md)
