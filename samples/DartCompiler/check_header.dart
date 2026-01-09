import 'dart:io';

void main() {
  final bytes = File('bin/Debug/net8.0/dart/hello.dill').readAsBytesSync();
  
  print('Header bytes (0-24):');
  for (var i = 0; i < 24; i++) {
    print('  [$i]: 0x${bytes[i].toRadixString(16).padLeft(2, '0')} (${bytes[i]})');
  }
}
