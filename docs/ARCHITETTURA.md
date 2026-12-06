# Architettura tecnica — v0.1.0

```mermaid
flowchart LR
    UI["Manager WPF (amministratore)"] --> CFG["config.json protetto"]
    UI --> PS["Manage-Service.ps1"]
    PS --> SCM["Service Control Manager"]
    PS --> FW["Firewall Windows"]
    SCM --> S["WolGateway (LocalService)"]
    CFG --> S
    IN["Client UDP"] --> FW --> S
    S --> CORE["Core: validazione e mapping"]
    CORE --> OUT["UDP broadcast sulla rete locale di uscita"]
    S --> LOG["relay.log"]
```

## Componenti e percorsi

| Componente | Responsabilità |
|---|---|
| Core | Generazione Magic Packet, verifica CIDR, calcolo broadcast, associazioni e invio UDP |
| Service | Lettura configurazione, ascolto in background, log e gestione arresto |
| Manager | Configurazione, import/export, test diretto, controllo servizio |
| Manage-Service.ps1 | Installazione, attivazione, arresto, stato e disinstallazione |
| Inno Setup | Creazione installer Windows x64 |
| GitHub Actions | Test, compilazione, smoke test e pubblicazione |

- Binari: `C:\Program Files\WOL Gateway\` (percorso predefinito).
- Configurazione: `C:\ProgramData\WolGateway\config.json`.
- Log: `C:\ProgramData\WolGateway\logs\relay.log` e copia ruotata `relay.log.1`.
- Nome servizio: `WolGateway`.
- Nome regola firewall: `WolGateway-Inbound-v1`.

## Formato del pacchetto

Il payload UDP standard accettato è di 102 byte: 6 byte FF seguiti da 16 copie dei 6 byte del MAC in ingresso. Il core confronta il payload esatto e rigenera il pacchetto per il MAC di destinazione. Non supporta payload estesi SecureOn, frame Ethernet grezzi, IPv6 o porte di ascolto multiple per una singola istanza.

```mermaid
flowchart TD
    A["Ricezione UDP IPv4"] --> B{"Sorgente autorizzata<br/>e non locale al gateway?"}
    B -->|No| X["Ignora"]
    B -->|Sì| C{"Payload esatto<br/>per un MAC configurato?"}
    C -->|No| X
    C -->|Sì| D{"Cooldown per associazione"}
    D -->|Attivo| X
    D -->|Scaduto| E["Genera pacchetto per MAC di destinazione"]
    E --> F["Bind all'IPv4 di uscita<br/>Invio UDP al broadcast"]
    F --> G["Registra inoltro o errore"]
```

Il cooldown è di 500 ms per associazione; non è una protezione completa contro abusi. Il servizio ignora i pacchetti originati da IP locali del gateway. Più associazioni con lo stesso MAC in ingresso possono produrre più inoltri: evitare duplicati involontari.

## Rete e sicurezza

Il listener si associa a tutte le interfacce IPv4 sulla porta configurata. Il firewall è vincolato all'eseguibile, alla porta e ai CIDR sorgente, ma non a una singola interfaccia di ingresso. Le reti autorizzate devono quindi essere fidate e non sovrapposte. Il programma non autentica crittograficamente il mittente, non cifra i pacchetti, non crea tunnel e non configura il router. Non esporre la porta a Internet.

Il servizio utilizza LocalService; il gestore richiede elevazione amministrativa. Il programma non richiede un account amministratore permanentemente connesso. La configurazione è riletta all'avvio, non dinamicamente. All'avvio sono previsti tentativi di validazione distanziati di 5 secondi per circa un minuto; il Service Control Manager dispone di azioni di recupero configurate. Una rete non disponibile può comunque richiedere intervento manuale. Un servizio Running non garantisce da solo che il listener sia pronto: verificare porta e log.

Il log registra avvio del listener, inoltri ed errori, non ogni pacchetto rifiutato. Forwarded significa che l'invio UDP non ha sollevato eccezioni: non è una conferma di accensione del PC.

## Limiti e verifiche

I test automatici coprono formato dei pacchetti, CIDR, broadcast, compilazione e ciclo di vita dell'installer/servizio/firewall. Non sono un test end-to-end del risveglio fisico né del comportamento dell'interfaccia WPF su tutte le versioni Windows. La VPN, il riavvio a freddo e il funzionamento con tutte le schede di rete richiedono verifica reale. Il supporto Windows 10/11 x64 dipende anche dalla compatibilità della versione del sistema con .NET 10.

[Torna alla guida principale](../README.md)
