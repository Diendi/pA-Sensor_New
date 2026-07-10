main 20230904: contains working implementation of concatenating the two samples into one uint32 and sending
that through UART

main 20230905: contains working implementation documented in software notes slide 36 ff, sending 4 data bytes and
1 sync byte ('$', or 36); kind of works but if byte stream contains a 36, sync could be lost or not found at all
	this could be 'guaranteed' to work if it can be ensured that the connection to PC is opened ONLY when
	both sensor iputs are 0

main 20230906: as 20230905 but with 255 as sync byte. if sync is achieved at startup of C# UI, it should be guaranteed
	for rest of program