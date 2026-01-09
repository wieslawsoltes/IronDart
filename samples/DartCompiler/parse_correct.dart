import 'dart:io';
import 'dart:typed_data';

// Based on analysis of the actual dill structure:
// - Strings are NOT stored in a global string table
// - They are inline length-prefixed UTF8
// - But the library format differs from what we assumed

void main() {
  final file = File('hello.dill');
  final bytes = file.readAsBytesSync();
  final size = bytes.length;
  final data = ByteData.sublistView(Uint8List.fromList(bytes));
  
  print('=== Kernel Binary v125 Analysis ===');
  print('File size: $size bytes');
  
  // Read component index from end
  int pos = size - 4;
  final componentFileSize = data.getUint32(pos, Endian.big);
  pos -= 4;
  final libraryCount = data.getUint32(pos, Endian.big);
  
  // Read library offsets
  pos -= 4 * (libraryCount + 1);
  final libraryOffsets = <int>[];
  for (int i = 0; i <= libraryCount; i++) {
    libraryOffsets.add(data.getUint32(pos + i * 4, Endian.big));
  }
  
  print('Library count: $libraryCount');
  print('First lib offset: ${libraryOffsets[0]}');
  print('Last lib end: ${libraryOffsets.last}');
  
  // Try to understand the string references format
  // Looking at offset data at 7943024 (binaryOffsetForStringTable) shows 0,0,0,0
  // This means the string table has 0 entries (all strings are inline!)
  
  print('\n=== Examining String References ===');
  
  // In Kernel format, StringReference can be:
  // - An index into the string table (if string table is populated)
  // - OR an inline length-prefixed string
  
  // Looking at the library structure, let's decode it properly
  // The format after the tag byte and flags appears to be:
  // - Flags (1 byte)
  // - LanguageVersion major (UInt30)
  // - LanguageVersion minor (UInt30)
  // - CanonicalName index (UInt30) 
  // - Name index (UInt30) - index into string table
  // - FileUri index (UInt30) - index into URI table
  
  // The URI table is at offset 3645130 (marked as constantTable)
  // Let's parse the URI table first
  
  print('\n=== URI Table (at 3645130) ===');
  int uriPos = 3645130;
  final uriCount = data.getUint32(uriPos, Endian.big);
  uriPos += 4;
  print('URI count: $uriCount');
  
  // URIs are length-prefixed
  final uris = <String>[];
  for (int i = 0; i < uriCount && i < 10; i++) {
    final len = bytes[uriPos];
    uriPos++;
    if (len > 0 && uriPos + len < size) {
      final uri = String.fromCharCodes(bytes.sublist(uriPos, uriPos + len));
      uris.add(uri);
      print('URI $i (len=$len): "${uri.length > 60 ? uri.substring(0,60)+"..." : uri}"');
      uriPos += len;
    }
  }
  
  // Now let's properly parse a library
  print('\n=== Library Parsing (SDK-style) ===');
  
  // Find the user library (the last one with actual code)
  // SDK libraries are at indices 0-19, user library at index 20
  final userLibStart = libraryOffsets[libraryCount - 1];
  final userLibEnd = libraryOffsets[libraryCount];
  
  print('User library: offset $userLibStart-$userLibEnd');
  print('First 100 bytes: ${bytes.sublist(userLibStart, userLibStart+100)}');
  
  // Let's parse the library header:
  var r = Reader(bytes, userLibStart);
  
  final tag = r.readByte();
  print('Tag: $tag (should be 2)');
  
  final flags = r.readByte();
  print('Flags: $flags');
  
  final langMajor = r.readUInt30();
  final langMinor = r.readUInt30();
  print('Language: $langMajor.$langMinor');
  
  // CanonicalNameIndex (index into canonical names table)
  final canonIdx = r.readUInt30();
  print('CanonicalNameIndex: $canonIdx');
  
  // LibraryReference is different - it encodes library index and flag
  // Let's check how name is encoded
  
  // In the new format, name and URI might be indices, not inline strings
  // But what table are they indices into?
  
  // Let's examine the canonical names table
  print('\n=== Canonical Names Table ===');
  
  // Read more fields from component index
  pos = size - 4;
  pos -= 4; // skip componentFileSize
  pos -= 4; // skip libraryCount
  pos -= 4 * (libraryCount + 1); // skip libraryOffsets
  pos -= 4; // skip nnbdMode
  pos -= 4; // skip mainMethodReference
  pos -= 4; // startOfComponentIndex
  pos -= 4; // stringTable
  pos -= 4; // metadataMappings  
  pos -= 4; // metadataPayloads
  
  final canonNamesOffset = data.getUint32(pos, Endian.big);
  print('CanonicalNames offset: $canonNamesOffset');
  
  // The canonical names table format:
  // UInt30 count
  // For each entry: UInt30 biasedParentIndex, UInt30 nameStringIndex
  
  // But nameStringIndex points into the string table, which is empty!
  // So names must be stored differently...
  
  // Let's look at what's actually at the canonical names offset
  print('Data at canonical names offset:');
  print('  ${bytes.sublist(canonNamesOffset, canonNamesOffset + 50)}');
  
  // Trying a different interpretation: the canonical names might have inline strings
  var cn = Reader(bytes, canonNamesOffset);
  final cnCount = cn.readUInt30();
  print('Canonical names count: $cnCount');
  
  // Read first few canonical names
  for (int i = 0; i < 20 && i < cnCount; i++) {
    final parent = cn.readUInt30();
    final nameIdx = cn.readUInt30();
    print('  [$i] parent=$parent, nameIdx=$nameIdx');
  }
}

class Reader {
  final List<int> bytes;
  int pos;
  
  Reader(this.bytes, this.pos);
  
  int readByte() => bytes[pos++];
  
  int readUInt30() {
    int byte1 = bytes[pos++];
    if (byte1 < 0x80) return byte1;
    if (byte1 < 0xC0) {
      return ((byte1 & 0x3F) << 8) | bytes[pos++];
    }
    return ((byte1 & 0x3F) << 24) | 
           (bytes[pos++] << 16) | 
           (bytes[pos++] << 8) | 
           bytes[pos++];
  }
  
  String readString() {
    final len = readUInt30();
    if (len == 0) return '';
    final str = String.fromCharCodes(bytes.sublist(pos, pos + len));
    pos += len;
    return str;
  }
}
