# Contribuire a WOL Gateway

Segnala problemi o idee nelle [Issue](https://github.com/Reymaster93/WOL-Gateway/issues). Prima di aprire una segnalazione controlla la [guida principale](README.md) e le issue esistenti.

Per modifiche al codice, crea un fork e un branch dedicato; descrivi nella pull request la motivazione, il comportamento atteso, i rischi e i test eseguiti. Mantieni compatibili le configurazioni JSON esistenti oppure documenta esplicitamente le migrazioni.

Ambiente di sviluppo: Windows x64, SDK .NET 10 e Inno Setup 6 per l'installer. Esegui `dotnet run --project tests/WolGateway.Tests -c Release`. Per modifiche al servizio, al firewall o all'installer usa una macchina virtuale o una macchina di test dedicata. Lo smoke test installa e disinstalla il programma: non eseguirlo su un sistema di produzione.

Non includere configurazioni personali, indirizzi MAC reali, token o log non anonimizzati nei commit. Non disabilitare le restrizioni di rete o i permessi di sicurezza per aggirare un test.

Le contribuzioni sono soggette alla licenza MIT del progetto.
