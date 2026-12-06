# Guida all'interfaccia — v0.1.0

L'interfaccia è in inglese. Questa guida usa le etichette del codice sorgente, non screenshot del programma in esecuzione.

## Schema illustrativo (non screenshot)

```mermaid
flowchart TD
    A["Allowed IPv4 source CIDRs<br/>Reti autorizzate"]
    B["UDP listen port<br/>Porta di ingresso"]
    C["Targets<br/>Tabella associazioni MAC e IP"]
    D["Scheda di uscita + IP facoltativo"]
    E["Calculate broadcast for selected row"]
    F["Import JSON / Export JSON"]
    G["Save and activate service"]
    H["Stop service and disable auto-start"]
    I["Send test wake to selected target"]
    J["Service status / View relay log"]
    A ~~~ B
    B ~~~ C
    C --> D --> E
    E ~~~ F
    F ~~~ G
    G ~~~ H
    H ~~~ I
    I ~~~ J
```

## Campi

| Campo | Significato | Esempio |
|---|---|---|
| Allowed IPv4 source CIDRs | Reti o singoli IP autorizzati a inviare richieste, separati da virgola | 192.168.1.0/24 |
| UDP listen port | Porta UDP di ricezione sul gateway | 9 |
| Name | Nome descrittivo della riga | PC esempio |
| IncomingMac | MAC che il client inserisce nel Magic Packet | 02:00:00:00:00:01 |
| DestinationMac | MAC della scheda realmente in grado di svegliare il PC | 02:00:00:00:00:02 |
| LocalAddress | IPv4 della scheda di uscita del gateway | 192.168.50.1 |
| BroadcastAddress | Broadcast della rete di uscita | 192.168.50.255 |
| Port | Porta UDP di destinazione | 9 |
| TargetIp | IPv4 del PC da svegliare (facoltativo) | 192.168.50.2 |

Tutti gli indirizzi sono di esempio. Non usare il MAC del gateway come DestinationMac.

## Procedura

1. Compila reti autorizzate e porta.
2. Nella riga vuota della tabella inserisci nome e MAC. Seleziona la riga; scegli la scheda Ethernet di uscita nel menu a tendina.
3. Inserisci l'IP del PC di destinazione nel campo facoltativo sotto il menu e premi **Calculate broadcast for selected row**. Controlla i valori risultanti nella tabella. Puoi anche inserire i campi direttamente.
4. Aggiungi una seconda riga per un MAC alternativo o un altro PC, se necessario. Per eliminare una riga, selezionala e usa Canc fuori dalla modalità di modifica della cella.
5. Premi **Export JSON** per conservare una copia, poi **Save and activate service**.
6. Verifica **Service status**, quindi prova **Send test wake to selected target** e infine il client reale.

## Pulsanti

| Etichetta | Funzione |
|---|---|
| Refresh network adapters | Ricarica l'elenco delle schede IPv4 disponibili |
| Calculate broadcast for selected row | Imposta IP locale e broadcast dalla scheda scelta sulla riga selezionata |
| Import JSON | Carica la configurazione nella finestra, senza attivarla |
| Export JSON | Esporta i valori validati attualmente inseriti |
| Save and activate service | Salva la configurazione, aggiorna firewall e avvia il servizio automatico |
| Stop service and disable auto-start | Ferma il servizio, imposta avvio manuale e rimuove la regola dedicata |
| Send test wake to selected target | Invia un Magic Packet direttamente in uscita, anche senza il servizio attivo |
| Service status | Mostra stato, modalità di avvio e regola firewall |
| View relay log | Apre il file di log nel Blocco note, se esiste |

Il test diretto richiede una configurazione valida e non dimostra che il client riesca a raggiungere il servizio. Chiudere la finestra non arresta il servizio. Le modifiche in memoria si applicano soltanto con Save and activate service.

[Torna alla guida principale](../README.md)
