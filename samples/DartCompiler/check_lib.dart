import 'dart:io';

void main() {
  final bytes = File('bin/Debug/net8.0/dart/hello.dill').readAsBytesSync();
  
  // Library 0 starts at offset 19
  var pos = 19;
  print('Bytes at library start (19-40):');
  for (var i = 0; i < 20; i++) {
    print('  [$pos]: 0x${bytes[pos].toRadixString(16).padLeft(2, '0')} (${bytes[pos]})');
    pos++;
  }
}
