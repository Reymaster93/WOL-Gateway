# Domande frequenti

**Devo installare il programma su entrambi i computer?**  
No. Installalo sul PC gateway, che rimane acceso. Il PC da svegliare deve avere soltanto il Wake-on-LAN configurato e un collegamento di rete idoneo.

**Serve davvero una seconda scheda di rete?**  
Non necessariamente. Serve un percorso di uscita funzionante verso la scheda che può svegliare il PC. Se l'accensione diretta sulla LAN funziona già, il gateway potrebbe essere superfluo.

**Perché due MAC diversi?**  
Il client può conoscere il MAC Wi-Fi del PC, mentre il risveglio effettivo è possibile attraverso Ethernet. Il gateway converte il MAC contenuto nel pacchetto in quello della scheda di destinazione. Entrambi possono coincidere.

**Perché un IP statico se il Wake-on-LAN usa il MAC?**  
L'IP della scheda di uscita permette al gateway di selezionare la rete e calcolare il broadcast. L'IP del PC da svegliare è facoltativo nel gestore e non è il destinatario unicast del pacchetto di uscita.

**Devo cambiare il router?**  
No, per la topologia Ethernet diretta non sono normalmente necessarie modifiche al router. Non aprire porte su Internet.

**Posso chiudere il gestore?**  
Sì. Una volta attivato il servizio Windows, il gestore non deve rimanere aperto.

**Funziona a PC completamente spento?**  
Dipende dall'hardware. La scheda deve rimanere alimentata e BIOS e driver devono consentire il risveglio dallo stato in cui si trova il PC. Non funziona quando il PC è privo di alimentazione.

**Posso svegliare più PC?**  
Sì, aggiungendo associazioni distinte. Per più dispositivi cablati nella stessa sottorete può servire uno switch Ethernet. Se ogni PC usa una rete differente, seleziona la scheda e il broadcast appropriati per ciascuna associazione.

**Funziona da fuori casa?**  
Il software accetta unicast IPv4 da sorgenti autorizzate. Una VPN già configurata può fornire tale percorso; il funzionamento effettivo deve essere verificato. Non è un servizio cloud.

**Il test locale funziona ma da telefono no: perché?**  
Il pulsante di test invia direttamente dalla scheda di uscita, mentre il telefono deve prima raggiungere il listener. Controlla autorizzazioni di rete locale dell'app, VPN, indirizzo, MAC, porta e isolamento Wi-Fi.

**Posso usare il vecchio script insieme al nuovo programma?**  
Non sulla stessa porta UDP se entrambi devono ascoltarla in esclusiva. Per il collaudo parallelo usa una porta differente e un client configurabile.

**Perché Windows mostra un avviso sull'installer?**  
La prima release non ha firma digitale. Scarica solamente dal repository ufficiale e confronta il checksum. Il checksum controlla l'integrità rispetto al valore pubblicato, ma non sostituisce una firma digitale né garantisce che il software sia privo di vulnerabilità.

**Il programma raccoglie dati?**  
Non è implementata telemetria o comunicazione cloud. I file locali possono contenere informazioni di rete: proteggili e anonimizzali prima di condividerli.

[Torna alla guida principale](../README.md)
