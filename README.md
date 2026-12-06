# WOL Gateway

**Accendi i tuoi computer da remoto, anche quando il Wake-on-LAN deve attraversare reti o schede di rete differenti.**

WOL Gateway è un'applicazione gratuita e open source per Windows che riceve i Magic Packet Wake-on-LAN e li inoltra sulla scheda di rete scelta. È utile, ad esempio, quando Moonlight raggiunge un computer tramite Wi-Fi, ma l'accensione del PC deve avvenire attraverso Ethernet.

## Scarica e installa

[**Scarica WOL Gateway — installer Windows (.exe)**](https://github.com/Reymaster93/WOL-Gateway/releases/download/v0.1.0/WOL-Gateway-Setup.exe)

[Pagina delle release](https://github.com/Reymaster93/WOL-Gateway/releases) · [Risultati delle compilazioni e dei test](https://github.com/Reymaster93/WOL-Gateway/actions)

**Versione 0.1.0 — Windows 10/11 a 64 bit.** La release viene pubblicata automaticamente solo dopo il superamento dei test previsti dalla pipeline. Se il collegamento diretto non è ancora disponibile, verifica lo stato delle compilazioni. L'installer non è firmato digitalmente; Windows SmartScreen potrebbe mostrare un avviso. Verifica la provenienza del file e il checksum SHA-256 allegato alla release.

## Funzionalità

- Gestione di più computer e associazione tra MAC in ingresso e MAC di destinazione.
- Selezione delle schede di rete e calcolo automatico dell'indirizzo broadcast.
- Ricezione di Magic Packet UDP in modalità Broadcast o Unicast.
- Servizio Windows con avvio automatico, anche senza accesso dell'utente.
- Configurazione automatica delle regole firewall dedicate.
- Autorizzazione selettiva di reti locali e indirizzi VPN.
- Importazione ed esportazione della configurazione in formato JSON.
- Test di invio Wake-on-LAN e registro degli eventi.
- Nessuna dipendenza da Docker, nessun servizio cloud o telemetria.

## Come funziona

```text
Moonlight / App Wake-on-LAN
            |
            | UDP (Magic Packet)
            v
       WOL Gateway
   Ricezione e validazione
            |
            | Scheda di rete di uscita
            | Broadcast diretto
            v
       PC da accendere
```

Il programma controlla l'indirizzo IP del mittente e il MAC contenuto nel pacchetto. Se corrispondono alla configurazione autorizzata, genera un Magic Packet per il MAC di destinazione e lo invia sulla rete di uscita.

## Configurazione

1. Scarica ed esegui l'installer come amministratore. Il servizio viene registrato ma non avviato automaticamente durante l'installazione.
2. Apri **WOL Gateway** dal menu Start.
3. Indica le reti IPv4 autorizzate in formato CIDR e la porta UDP di ascolto (normalmente 9).
4. Aggiungi una riga per ciascun MAC in ingresso. Inserisci il nome del dispositivo, il MAC in ingresso, il MAC di destinazione e la porta UDP di destinazione.
5. Seleziona la riga e la scheda di rete di uscita. Inserisci, se desiderato, l'IPv4 del PC da accendere e usa **Calculate broadcast for selected row**. Se un PC deve rispondere a più MAC in ingresso, aggiungi più righe con la stessa destinazione.
6. Esporta una copia JSON della configurazione e seleziona **Save and activate service**. L'applicazione crea la propria regola firewall e abilita l'avvio automatico.
7. Controlla **Service status** e **View relay log**. Prova il pulsante **Send test wake to selected target**, poi verifica l'accensione dal dispositivo client.

Il BIOS, la scheda di rete e il sistema operativo del computer di destinazione devono supportare ed essere configurati per il Wake-on-LAN. L'applicazione non modifica gli IP statici, il BIOS, il router, le VPN o i driver del PC. L'IP del PC aiuta a verificare la sottorete: l'accensione avviene mediante MAC e broadcast.

## Esempio di rete (indirizzi fittizi)

| Parametro | Valore |
|---|---|
| Rete di ingresso autorizzata | 192.0.2.0/24 |
| IP della scheda di uscita del gateway | 198.51.100.1/24 |
| IP del PC di destinazione | 198.51.100.2 |
| MAC in ingresso | 02:00:00:00:00:01 |
| MAC di destinazione | 02:00:00:00:00:02 |
| Broadcast di uscita | 198.51.100.255 |
| Porta UDP | 9 |

## Migrazione da un relay esistente

L'installer non modifica né rimuove attività pianificate, servizi o regole firewall estranee al programma. Due listener esclusivi non possono utilizzare contemporaneamente la stessa porta UDP.

Per provare WOL Gateway senza interrompere un relay esistente, imposta temporaneamente una porta differente (ad esempio 39009) e usa un client Wake-on-LAN configurabile. Per utilizzare Moonlight sulla porta 9, arresta manualmente il vecchio relay prima di attivare il nuovo. Conserva lo script precedente fino al collaudo. Per tornare indietro, arresta WOL Gateway dal gestore e riavvia il relay precedente.

## VPN

È possibile configurare l'invio Unicast verso l'IPv4 VPN del gateway, autorizzando l'indirizzo del mittente (preferibilmente /32). La VPN deve essere già operativa e consentire il traffico. L'applicazione non configura il tunnel e non apre porte sul router. I Magic Packet non dispongono di autenticazione crittografica: utilizza reti fidate e ACL restrittive. Il funzionamento tramite VPN richiede un collaudo reale.

## Backup, ripristino e disinstallazione

Prima di formattare o reinstallare Windows, esporta la configurazione JSON. Dopo la reinstallazione, importa il file, verifica le schede di rete e gli indirizzi IP, quindi riattiva il servizio. Conserva il backup in un luogo sicuro.

La disinstallazione tramite le impostazioni di Windows o il menu Start rimuove il servizio e la regola firewall dedicati, ma conserva i dati in `C:\ProgramData\WolGateway`. Per reinstallare questa versione, esporta e sposta prima la cartella dei dati conservati. Gli aggiornamenti sul posto non sono ancora supportati.

## Architettura e sicurezza

- C# / .NET 10, interfaccia WPF e servizio Windows con account LocalService.
- Validazione rigorosa dei Magic Packet di 102 byte, autorizzazione delle sorgenti IPv4, inoltro limitato al broadcast di una scheda locale, esclusione dei pacchetti propri e limitazione delle ripetizioni.
- File eseguibili in Program Files e configurazione in ProgramData con permessi limitati; regole firewall associate all'eseguibile e alle sorgenti consentite.
- Registro di circa 1 MiB con una copia ruotata. Le modifiche richiedono la riattivazione del servizio. Se l'attivazione fallisce, correggi la configurazione e riprova.
- Nessun accesso cloud o inoltro di porte del router.

## Sviluppo e stato del progetto

Il codice è organizzato in Core, Service e Manager. I test si eseguono con:

```shell
dotnet run --project tests/WolGateway.Tests -c Release
```

GitHub Actions compila gli eseguibili autonomi Windows x64, genera l'installer tramite Inno Setup e verifica installazione, servizio, firewall e disinstallazione. La release ufficiale viene pubblicata solo dopo il superamento dei test automatici.

Questa è la prima release ufficiale: i test automatici sono previsti dalla pipeline, ma restano da verificare su hardware reale l'accensione da sospensione e spegnimento, il riavvio del gateway senza login e il funzionamento tramite VPN. L'interfaccia dell'applicazione è attualmente in inglese.

## Licenza

[MIT](LICENSE) — software libero e open source.
