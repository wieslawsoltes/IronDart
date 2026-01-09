import 'dart:io';
import 'dart:typed_data';

void main() async {
  final file = File('hello.dill');
  final bytes = await file.readAsBytes();
  final len = bytes.length;
  
  print('File length: $len bytes');
  print('\nLast 200 bytes:');
  for (int i = 0; i < 200; i += 4) {
    int offset = len - 200 + i;
    print('  ${offset.toString().padLeft(8)}: ${bytes[offset].toString().padLeft(3)} ${bytes[offset+1].toString().padLeft(3)} ${bytes[offset+2].toString().padLeft(3)} ${bytes[offset+3].toString().padLeft(3)}  |  LE=${readUint32LE(bytes, offset).toString().padLeft(10)}  BE=${readUint32BE(bytes, offset).toString().padLeft(10)}');
  }
  
  print('\nFirst 50 bytes:');
  for (int i = 0; i < 50; i += 4) {
    print('  ${i.toString().padLeft(8)}: ${bytes[i].toString().padLeft(3)} ${bytes[i+1].toString().padLeft(3)} ${bytes[i+2].toString().padLeft(3)} ${bytes[i+3].toString().padLeft(3)}  |  LE=${readUint32LE(bytes, i).toString().padLeft(10)}  BE=${readUint32BE(bytes, i).toString().padLeft(10)}');
  }
  
  // Check magic
  print('\nMagic check:');
  print('  Bytes 0-3: ${bytes[0]} ${bytes[1]} ${bytes[2]} ${bytes[3]}');
  print('  As hex: 0x${bytes[0].toRadixString(16)}${bytes[1].toRadixString(16)}${bytes[2].toRadixString(16)}${bytes[3].toRadixString(16)}');
  print('  Expected: 0x90ABCDEF');
  
  // Try to find component index size marker
  // The component index typically ends with: componentFileSizeInBytes, libraryCount
  print('\nLooking for reasonable library count (should be ~21):');
  for (int i = len - 200; i < len - 4; i++) {
    int valLE = readUint32LE(bytes, i);
    int valBE = readUint32BE(bytes, i);
    if (valLE >= 15 && valLE <= 30) {
      print('  Found $valLE (LE) at offset $i');
    }
    if (valBE >= 15 && valBE <= 30) {
      print('  Found $valBE (BE) at offset $i');
    }
  }
}

int readUint32LE(Uint8List bytes, int offset) {
  return bytes[offset] | (bytes[offset+1] << 8) | (bytes[offset+2] << 16) | (bytes[offset+3] << 24);
}

int readUint32BE(Uint8List bytes, int offset) {
  return (bytes[offset] << 24) | (bytes[offset+1] << 16) | (bytes[offset+2] << 8) | bytes[offset+3];
}
