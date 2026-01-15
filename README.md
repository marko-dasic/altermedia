Baza podataka je PostgreSql

Kreirana je 1 tabela "news" 

Aplikacija je pravljena u .NET 8

Korisnici se autentifikuju pomocu email adrese

Autorizovani korisnici su:
 - markodasic70@gmail.com
 - nikola.boric@altermedia.rs
 - boric.nikola@gmail.com

Email adresa se prosledjuje u header-u svakog request-a

Kreirano je 6 API endpoint-a:
 - GetAll koji dohvata sve vesti
 - GetById koji dohvata samo jednu odredjenu vest
 - Create koji kreira novu vest
 - TakeLock koji zakljucava odredjeni post tako da ostali korisnici ne mogu da edituju post. Email korisnika koji trenutno edituje se zapisuje u bazi. Maksimalno vreme jednog zakljucavanja vesti je 24 sata. 
 - Unlock koji oslobadja vest tako da od tog trenutka i drugi korisnici mogu da edituju tu vest. Ovaj endpoint sluzi u sucaju kada korisnik koji edituje vest nakon odredjenog vremena odustane od izmena
 - Update koji azurira vest, ali vest moze azurirati samo onaj korisnik koji ju je prethodno zakljucao.


