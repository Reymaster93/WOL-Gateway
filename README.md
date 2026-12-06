# WOL Gateway

**Accendi i tuoi computer da remoto, anche quando il Wake-on-LAN deve attraversare reti o schede di rete differenti.**

WOL Gateway è un'applicazione gratuita e open source per Windows che riceve i Magic Packet Wake-on-LAN e li inoltra sulla scheda di rete scelta. È utile, ad esempio, quando Moonlight raggiunge un computer tramite Wi-Fi, ma l'accensione del PC deve avvenire attraverso Ethernet.

[![Release](https://img.shields.io/github/v/release/Reymaster93/WOL-Gateway)](https://github.com/Reymaster93/WOL-Gateway/releases/latest)
[![Windows build](https://github.com/Reymaster93/WOL-Gateway/actions/workflows/build.yml/badge.svg)](https://github.com/Reymaster93/WOL-Gateway/actions/workflows/build.yml)
[![Licenza MIT](https://img.shields.io/badge/licenza-MIT-blue)](LICENSE)

## Indice

- [Download e requisiti](#scarica-e-installa)
- [Avvio rapido](#avvio-rapido)
- [Funzionamento e schema di rete](#come-funziona)
- [Creazione sottorete Ethernet](#prerequisiti-creare-la-sottorete-ethernet-dedicata)
- [Configurazione del programma](#configurazione)
- [Guida illustrativa all'interfaccia](docs/INTERFACCIA.md)
- [Esempi JSON scaricabili](examples/README.md)
- [Migrazione e VPN](#migrazione-da-un-relay-esistente)
- [Backup e ripristino](#backup-ripristino-e-disinstallazione)
- [Risoluzione dei problemi](#risoluzione-dei-problemi)
- [Checklist di collaudo](#checklist-di-collaudo)
- [Domande frequenti](docs/FAQ.md)
- [Architettura tecnica e limiti](docs/ARCHITETTURA.md)
- [Cronologia versioni](CHANGELOG.md) · [Contribuire](CONTRIBUTING.md) · [Sicurezza](SECURITY.md)

## Scarica e installa

[**Scarica WOL Gateway — installer Windows (.exe)**](https://github.com/Reymaster93/WOL-Gateway/releases/download/v0.1.0/WOL-Gateway-Setup.exe)

[Pagina delle release](https://github.com/Reymaster93/WOL-Gateway/releases) · [Risultati delle compilazioni e dei test](https://github.com/Reymaster93/WOL-Gateway/actions)

**Versione 0.1.0 — Windows 10/11 a 64 bit (versioni compatibili con .NET 10).** La release viene pubblicata automaticamente solo dopo il superamento dei test previsti dalla pipeline. Se il collegamento diretto non è ancora disponibile, verifica lo stato delle compilazioni. L'installer non è firmato digitalmente; Windows SmartScreen potrebbe mostrare un avviso. Verifica la provenienza del file e il checksum SHA-256 allegato alla release.

### Requisiti

- PC gateway Windows x64, versione compatibile con .NET 10, acceso durante l'utilizzo del relay.
- Privilegi amministrativi per installazione e configurazione.
- Almeno un percorso IPv4 in ingresso dal client e uno di uscita direttamente collegato alla rete del PC da svegliare. Per l'esempio Wi-Fi/Ethernet servono entrambe le interfacce sui due computer e un cavo RJ45.
- Scheda di destinazione con supporto Wake-on-LAN e alimentazione disponibile.
- Porta UDP di ascolto libera (normalmente 9).

L'installer contiene il runtime .NET necessario: non occorre installare separatamente l'SDK. Il programma va installato soltanto sul gateway.

### Verifica dell'installer

Scarica anche `SHA256SUMS.txt` dalla [release ufficiale](https://github.com/Reymaster93/WOL-Gateway/releases/tag/v0.1.0). Nella cartella di download, confronta il valore ottenuto con quello pubblicato:

```powershell
Get-FileHash .\WOL-Gateway-Setup.exe -Algorithm SHA256
```

Se non coincide, non eseguire il file. Il checksum non sostituisce la firma digitale.

## Avvio rapido

Questa procedura è pensata per due PC collegati via Wi-Fi alla rete domestica e mediante un cavo Ethernet diretto tra loro. Installa WOL Gateway soltanto sul PC che rimarrà acceso. Gli indirizzi indicati sono esempi: usa una sottorete Ethernet libera, distinta dalla rete domestica e dalle eventuali VPN.

### 1. Crea la sottorete Ethernet

Collega le porte Ethernet dei due PC con un cavo RJ45, lasciando attiva la normale connessione Wi-Fi.

Su entrambi i PC premi **Win + R**, digita `ncpa.cpl`, apri le proprietà della scheda **Ethernet** (non Wi-Fi), seleziona **Protocollo Internet versione 4 (TCP/IPv4)** > **Proprietà** > **Utilizza il seguente indirizzo IP**.

| Impostazione | PC gateway | PC da accendere |
|---|---|---|
| Indirizzo IPv4 Ethernet | 192.168.50.1 | 192.168.50.2 |
| Subnet mask | 255.255.255.0 | 255.255.255.0 |
| Gateway predefinito | Vuoto | Vuoto |
| DNS manuali | Nessuno | Nessuno |

Conferma con OK. La sottorete dedicata è `192.168.50.0/24`, con broadcast `192.168.50.255`. Non creare un bridge o abilitare la condivisione Internet. Se disponi già di una rete di uscita funzionante, puoi utilizzare quella senza crearne un'altra.

### 2. Prepara il PC da accendere

Abilita il Wake-on-LAN nel BIOS/UEFI e nelle proprietà della scheda Ethernet di Windows. Individua i MAC Wi-Fi ed Ethernet del PC da accendere con PowerShell:

```powershell
Get-NetAdapter | Format-Table Name, Status, MacAddress
```

Per Moonlight, il MAC in ingresso deve corrispondere a quello contenuto nel pacchetto del client; nell'esempio è il MAC Wi-Fi del PC. Il MAC di destinazione è quello Ethernet del medesimo PC.

### 3. Installa e configura WOL Gateway

Scarica l'[installer ufficiale](https://github.com/Reymaster93/WOL-Gateway/releases/latest), installalo sul gateway e apri il programma dal menu Start. Inserisci:

| Campo | Valore di esempio |
|---|---|
| Allowed IPv4 source CIDRs | 192.168.1.0/24 (adatta alla rete domestica reale) |
| UDP listen port | 9 |
| Name | PC esempio |
| IncomingMac | MAC Wi-Fi del PC da accendere (se utilizzato dal client) |
| DestinationMac | MAC Ethernet del PC da accendere |
| LocalAddress | 192.168.50.1 |
| TargetIp | 192.168.50.2 (facoltativo) |
| BroadcastAddress | 192.168.50.255 |
| Port | 9 |

Per calcolare automaticamente il broadcast, seleziona la riga, scegli la scheda Ethernet di uscita con IP `192.168.50.1/24` e premi **Calculate broadcast for selected row**. Aggiungi un'altra riga se il client utilizza un MAC in ingresso alternativo.

Esporta il backup con **Export JSON**, poi premi **Save and activate service**. Il programma configura il firewall e l'avvio automatico. Se un relay esistente occupa la porta 9, segui la procedura di migrazione prima di attivare il nuovo servizio.

### 4. Prova il Wake-on-LAN

- Seleziona il dispositivo e usa **Send test wake to selected target** per verificare l'invio diretto.
- Controlla **Service status** e **View relay log**.
- Con Moonlight, aggiungi il PC usando il suo IP Wi-Fi mentre è acceso, poi prova il risveglio a PC sospeso o spento.
- Con un'app Wake-on-LAN, usa il broadcast della rete domestica, il MAC in ingresso e la porta 9.
- Riavvia il gateway e prova nuovamente senza effettuare il login a Windows.

Il servizio continua a funzionare anche con l'interfaccia del programma chiusa. Il risveglio dipende dal supporto hardware del PC di destinazione.

Per approfondire: [configurazione dettagliata delle sottoreti](#prerequisiti-creare-la-sottorete-ethernet-dedicata), [guida ai campi e ai pulsanti](docs/INTERFACCIA.md), [esempi JSON](examples/README.md).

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

```mermaid
flowchart TD
    C["Client Moonlight / smartphone"]
    R["Router / Wi-Fi domestico<br/>192.168.1.0/24"]
    I["PC gateway — Wi-Fi<br/>192.168.1.20"]
    W["Servizio WOL Gateway<br/>Controllo IP sorgente e MAC in ingresso"]
    E["PC gateway — Ethernet<br/>192.168.50.1/24"]
    T["PC da accendere — Ethernet<br/>192.168.50.2/24"]
    F["PC da accendere — Wi-Fi<br/>192.168.1.30"]
    C -->|"Magic Packet UDP 9"| R
    R --> I
    I --> W
    W -->|"Generazione Magic Packet per MAC Ethernet"| E
    E -->|"Cavo Ethernet diretto<br/>Broadcast 192.168.50.255:9"| T
    R --- F
    T -.- F
```

Gli indirizzi e i MAC utilizzati negli esempi sono illustrativi. Il PC gateway deve essere acceso.

1. Il client invia un Magic Packet UDP sulla rete domestica, in broadcast oppure in unicast verso il gateway.
2. Il servizio verifica che l'IP sorgente appartenga a una rete autorizzata e che il pacchetto contenga un MAC in ingresso configurato.
3. Per ogni associazione valida genera un nuovo Magic Packet con il MAC Ethernet del PC da accendere.
4. Invia il pacchetto dalla scheda Ethernet del gateway all'indirizzo broadcast della sottorete dedicata.
5. Se la scheda Ethernet del PC di destinazione è alimentata e abilitata al Wake-on-LAN, può riattivare il computer.

Il gateway non esegue un bridge di rete né inoltra genericamente il traffico IP: rigenera soltanto i Magic Packet autorizzati. Dopo l'accensione, Moonlight può continuare a comunicare con il PC tramite la rete domestica.

## Prerequisiti: creare la sottorete Ethernet dedicata

Questa configurazione è utile se i due PC accedono alla rete domestica tramite Wi-Fi e si desidera collegarli direttamente via Ethernet per il Wake-on-LAN. Non è obbligatoria se esiste già una rete Ethernet separata e funzionante.

### 1. Collegamento fisico e piano IP

Collega le due porte Ethernet con un normale cavo di rete RJ45 (su schede moderne con Auto MDI-X non serve un cavo incrociato). Lascia il Wi-Fi dei due PC collegato normalmente al router.

| Impostazione | PC gateway (Ethernet) | PC da accendere (Ethernet) |
|---|---|---|
| Indirizzo IPv4 | 192.168.50.1 | 192.168.50.2 |
| Subnet mask | 255.255.255.0 | 255.255.255.0 |
| Lunghezza prefisso | 24 | 24 |
| Gateway predefinito | Lasciare vuoto | Lasciare vuoto |
| DNS | Lasciare vuoto | Lasciare vuoto |

- Rete Ethernet dedicata: `192.168.50.0/24`.
- Broadcast: `192.168.50.255`.
- Rete Wi-Fi domestica nell'esempio: `192.168.1.0/24`.

Scegli una sottorete privata che non si sovrapponga alle reti domestiche, aziendali, VPN o virtuali già presenti sui due PC. Se `192.168.50.0/24` è già utilizzata, scegline un'altra libera e adatta tutti gli indirizzi dell'esempio. Non modificare la configurazione Wi-Fi. Senza gateway e DNS sulla scheda Ethernet dedicata, la normale connessione a Internet continua a utilizzare la rete domestica secondo la configurazione esistente.

### 2. Configurazione tramite interfaccia Windows (consigliata)

Esegui questi passaggi su entrambi i PC:

1. Premi **Win + R**, digita `ncpa.cpl` e premi Invio.
2. Individua la scheda Ethernet collegata all'altro PC (non quella Wi-Fi o una scheda virtuale).
3. Fai clic destro sulla scheda, seleziona **Proprietà**.
4. Seleziona **Protocollo Internet versione 4 (TCP/IPv4)** e apri **Proprietà**.
5. Seleziona **Utilizza il seguente indirizzo IP** e inserisci i valori della tabella precedente per il PC in uso.
6. Lascia vuoti gateway predefinito e DNS (se necessario, lascia i DNS automatici senza configurare server manuali).
7. Conferma con **OK**.

Non creare un bridge, non abilitare la condivisione della connessione Internet (ICS) e non configurare un secondo router o un server DHCP. I due indirizzi statici sono sufficienti.

### 3. Alternativa tramite PowerShell

Esegui PowerShell come amministratore su ciascun PC. Prima individua il nome esatto della scheda e controlla la configurazione esistente:

```powershell
Get-NetAdapter | Format-Table Name, Status, MacAddress, InterfaceDescription
Get-NetIPConfiguration
Get-NetIPAddress -AddressFamily IPv4 | Format-Table InterfaceAlias, IPAddress, PrefixLength
Get-NetRoute -AddressFamily IPv4
```

I comandi seguenti sono destinati a una scheda Ethernet **dedicata**, senza indirizzi statici preesistenti o gateway configurati. Non eseguirli sulla scheda usata per Internet o per l'amministrazione remota. Se esiste già una configurazione statica, annotala e modifica i valori tramite le proprietà IPv4 indicate sopra, evitando di aggiungere indirizzi duplicati. Sostituisci `Ethernet` se la scheda ha un nome diverso.

**Sul PC gateway:**

```powershell
New-NetIPAddress -InterfaceAlias "Ethernet" -IPAddress 192.168.50.1 -PrefixLength 24
```

**Sul PC da accendere:**

```powershell
New-NetIPAddress -InterfaceAlias "Ethernet" -IPAddress 192.168.50.2 -PrefixLength 24
```

L'aggiunta dell'IP statico disattiva DHCP su quella scheda se era abilitato. Non specificare `-DefaultGateway`. Se la scheda aveva DNS manuali, rimuovili dalle proprietà IPv4 prima di procedere. Non serve disabilitare IPv6.

### 4. Verifica del collegamento

Con entrambi i PC accesi, dal gateway:

```powershell
Get-NetIPAddress -InterfaceAlias "Ethernet" -AddressFamily IPv4
ping -4 192.168.50.2
```

Dal PC di destinazione:

```powershell
Get-NetIPAddress -InterfaceAlias "Ethernet" -AddressFamily IPv4
ping -4 192.168.50.1
```

Windows seleziona l'interfaccia di uscita in base alla tabella di routing: la sottorete dedicata deve essere distinta dalle altre reti. Per controllare la rotta verso il PC di destinazione puoi usare `Find-NetRoute -RemoteIPAddress 192.168.50.2` sul gateway.

Se il ping non risponde, verifica lo stato del cavo, gli IP e la subnet mask. Windows può bloccare ICMP su una rete classificata come pubblica: il mancato ping non dimostra da solo che il collegamento o il Wake-on-LAN non funzionino. Non disattivare il firewall per effettuare il test.

### 5. Preparazione del PC da accendere

- Abilita il Wake-on-LAN nel BIOS/UEFI (la voce può chiamarsi Wake on LAN, Power On by PCI-E o PME).
- In Gestione dispositivi, controlla le proprietà della scheda **Ethernet**: abilita il risveglio tramite Magic Packet e, se presente e supportata, l'opzione di risveglio da spegnimento.
- Con `Get-NetAdapter` rileva il MAC Ethernet da usare come destinazione e il MAC Wi-Fi eventualmente utilizzato dal client come MAC in ingresso.
- In Gestione dispositivi > scheda Ethernet > Risparmio energia, se disponibile, verifica che il dispositivo sia autorizzato a riattivare il PC e che il risveglio sia limitato ai Magic Packet.
- Se il risveglio da spento non funziona, verifica l'avvio rapido di Windows e le opzioni del BIOS (ad esempio ErP/Deep Sleep), consultando il manuale della scheda madre. Non disabilitare indiscriminatamente il risparmio energetico.
- Verifica separatamente sospensione, ibernazione e spegnimento: il supporto dipende da hardware, firmware, driver e configurazione energetica. Il risveglio da S5 non è garantito da Windows; alcuni firmware lo supportano. Il PC deve rimanere alimentato. Vedi [documentazione Microsoft sul Wake-on-LAN](https://learn.microsoft.com/it-it/troubleshoot/windows-client/setup-upgrade-and-drivers/wake-on-lan-feature).

Per verificare le impostazioni sul PC da accendere, apri PowerShell come amministratore:

```powershell
powercfg /a
powercfg /devicequery wake_armed
Get-NetAdapterPowerManagement -Name "Ethernet" | Format-List *
powercfg /lastwake
```

Sostituisci `Ethernet` con il nome effettivo della scheda. I comandi sono diagnostici e non modificano le impostazioni.

### 6. Valori da inserire in WOL Gateway

| Campo | Valore di esempio |
|---|---|
| Allowed IPv4 source CIDRs | 192.168.1.0/24 |
| UDP listen port | 9 |
| IncomingMac | MAC Wi-Fi del PC di destinazione, se è quello utilizzato da Moonlight |
| DestinationMac | MAC Ethernet del PC di destinazione |
| LocalAddress | 192.168.50.1 |
| TargetIp | 192.168.50.2 |
| BroadcastAddress | 192.168.50.255 |
| Port | 9 |

Se un client invia direttamente il MAC Ethernet, crea un'ulteriore associazione con quel MAC sia in ingresso sia in destinazione. Il campo TargetIp è facoltativo e serve alla verifica della sottorete: il risveglio non avviene mediante una connessione a tale indirizzo IP.

### 7. Configurazione del client

- **Moonlight:** aggiungi il PC tramite il suo indirizzo Wi-Fi mentre è acceso, poi usa il normale comando Wake-on-LAN dalla rete domestica. L'inoltro dipende dal MAC effettivamente inviato dal client.
- **App Wake-on-LAN:** per il broadcast, usa l'IP Wi-Fi del PC di destinazione, la subnet mask della rete domestica (nell'esempio 255.255.255.0), il MAC in ingresso configurato e la porta UDP 9. Per l'unicast, usa invece l'indirizzo IP del gateway sulla rete domestica, non l'IP della sua scheda Ethernet dedicata.
- **VPN:** richiede un percorso unicast raggiungibile e autorizzato; non presupporre che il broadcast attraversi il tunnel.

### 8. Ripristino della configurazione Ethernet

Se non desideri più utilizzare la sottorete dedicata, arresta WOL Gateway, scollega il cavo e ripristina su entrambi i PC le impostazioni IPv4 precedenti. Se la scheda utilizzava DHCP, seleziona nuovamente **Ottieni automaticamente un indirizzo IP** e **Ottieni indirizzo server DNS automaticamente**. Non modificare il Wi-Fi.

## Configurazione

Prima di procedere, completa la configurazione della rete di uscita come indicato nella sezione precedente, oppure usa una sottorete Ethernet già disponibile.

1. Scarica ed esegui l'installer come amministratore. Il servizio viene registrato ma non avviato automaticamente durante l'installazione.
2. Apri **WOL Gateway** dal menu Start.
3. Indica le reti IPv4 autorizzate in formato CIDR e la porta UDP di ascolto (normalmente 9).
4. Aggiungi una riga per ciascun MAC in ingresso. Inserisci il nome del dispositivo, il MAC in ingresso, il MAC di destinazione e la porta UDP di destinazione.
5. Seleziona la riga e la scheda di rete di uscita. Inserisci, se desiderato, l'IPv4 del PC da accendere e usa **Calculate broadcast for selected row**. Se un PC deve rispondere a più MAC in ingresso, aggiungi più righe con la stessa destinazione.
6. Esporta una copia JSON della configurazione e seleziona **Save and activate service**. L'applicazione crea la propria regola firewall e abilita l'avvio automatico.
7. Controlla **Service status** e **View relay log**. Prova il pulsante **Send test wake to selected target**, poi verifica l'accensione dal dispositivo client.

Il BIOS, la scheda di rete e il sistema operativo del computer di destinazione devono supportare ed essere configurati per il Wake-on-LAN. L'applicazione non modifica gli IP statici, il BIOS, il router, le VPN o i driver del PC. L'IP del PC aiuta a verificare la sottorete: l'accensione avviene mediante MAC e broadcast.

### Configurazione tramite file JSON

Puoi importare un [esempio per un PC](examples/direct-ethernet.json) oppure un [esempio per più PC](examples/multiple-computers.json). Sono modelli da adattare, non configurazioni universali: sostituisci IP, reti e MAC fittizi prima di attivare il servizio. Per le istruzioni vedi [guida agli esempi](examples/README.md).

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

## Risoluzione dei problemi

| Problema | Controlli da effettuare |
|---|---|
| Il servizio non parte | Verifica gli indirizzi delle schede, le reti autorizzate e la disponibilità della porta UDP. Controlla Service status e View relay log. |
| La porta UDP 9 è occupata | Identifica il processo; arresta il vecchio relay solo se lo riconosci. Non terminare processi sconosciuti. |
| Il test dal gestore funziona, ma Moonlight no | Verifica il MAC in ingresso, la rete sorgente, il firewall e il broadcast del client. Il test locale invia direttamente il pacchetto di uscita, senza verificare la ricezione del servizio. |
| Il client non sveglia il PC | Controlla indirizzo, MAC, porta e subnet del client; accertati che il gateway sia acceso e che la rete Wi-Fi non isoli i dispositivi. Su iPhone consenti all'app l'accesso alla rete locale, se richiesto. |
| Il log mostra Forwarded, ma il PC non si accende | L'invio UDP non prova che il PC abbia ricevuto il pacchetto o si sia acceso. Verifica cavo, MAC Ethernet, alimentazione della scheda e impostazioni BIOS/driver. |
| Il risveglio funziona solo dalla sospensione o solo da spento | Verifica gli stati energetici supportati e le opzioni Wake-on-LAN del produttore. |
| Il servizio non riparte dopo il riavvio | Controlla che l'avvio sia automatico, che il servizio sia in esecuzione e che l'indirizzo statico di uscita sia ancora disponibile. |
| La VPN non funziona | Verifica raggiungibilità unicast, IP sorgente effettivo, ACL della VPN e porta UDP. Non usare il broadcast attraverso un tunnel che non lo supporta. |

Sul gateway, da PowerShell come amministratore:

```powershell
Get-Service -Name WolGateway
Get-NetUDPEndpoint -LocalPort 9
Get-NetFirewallRule -Name WolGateway-Inbound-v1
Get-Content "$env:ProgramData\WolGateway\logs\relay.log" -Tail 30
```

Se è stata scelta una porta diversa, sostituisci 9. Il log registra avvio, inoltri ed errori; nella versione 0.1.0 non registra ogni pacchetto scartato. Non esporre la porta UDP 9 a Internet.

## Checklist di collaudo

- [ ] Entrambi i PC hanno indirizzi Ethernet statici e distinti sulla stessa sottorete.
- [ ] Il servizio risulta in esecuzione e la porta UDP è in ascolto.
- [ ] L'invio di prova dal gestore accende il PC.
- [ ] Il client reale accende il PC dalla sospensione.
- [ ] Il client reale accende il PC da spento, se l'hardware supporta questa modalità.
- [ ] Il servizio funziona dopo il riavvio del gateway senza effettuare il login.
- [ ] La configurazione è stata esportata in JSON.
- [ ] Se prevista, la connessione VPN è stata verificata separatamente.

Questa checklist riguarda l'hardware dell'utente; il superamento dei test automatici non equivale al collaudo fisico.

## Aggiornamenti

La versione 0.1.0 non supporta l'aggiornamento sul posto. Quando sarà disponibile una nuova versione, esporta la configurazione JSON, arresta il servizio tramite il gestore, disinstalla la versione precedente e conserva altrove la cartella dati `C:\ProgramData\WolGateway` (non lasciarla nella posizione originale durante la nuova installazione). Installa la nuova versione seguendo le sue note di rilascio, importa il backup e riattiva il servizio. Conserva l'installer precedente per un eventuale ripristino.

## Segnalazioni e contributi

Per problemi o proposte apri una [Issue su GitHub](https://github.com/Reymaster93/WOL-Gateway/issues/new). Indica versione dell'applicazione, versione di Windows, configurazione di rete generale, comportamento atteso e osservato, passaggi per riprodurre il problema ed eventuali messaggi del log. Oscura MAC, IP personali, credenziali e informazioni sensibili prima di pubblicare configurazioni o log.

## Altre risorse

- [FAQ — domande frequenti](docs/FAQ.md)
- [Architettura tecnica, flusso dei pacchetti e limiti](docs/ARCHITETTURA.md)
- [Cronologia delle versioni](CHANGELOG.md)
- [Come contribuire](CONTRIBUTING.md)
- [Politica di sicurezza e segnalazione vulnerabilità](SECURITY.md)

## Sviluppo e stato del progetto

Il codice è organizzato in Core, Service e Manager. I test si eseguono con:

```shell
dotnet run --project tests/WolGateway.Tests -c Release
```

GitHub Actions compila gli eseguibili autonomi Windows x64, genera l'installer tramite Inno Setup e verifica installazione, servizio, firewall e disinstallazione. La release ufficiale viene pubblicata solo dopo il superamento dei test automatici.

Questa è la prima release ufficiale: la pipeline di pubblicazione di v0.1.0 è terminata con esito positivo, ma restano da verificare su hardware reale l'accensione da sospensione e spegnimento, il riavvio del gateway senza login e il funzionamento tramite VPN. L'interfaccia dell'applicazione è attualmente in inglese.

## Licenza

[MIT](LICENSE) — software libero e open source.
