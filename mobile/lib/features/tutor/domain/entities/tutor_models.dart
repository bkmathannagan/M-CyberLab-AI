class TutorConversationListItem {
  const TutorConversationListItem({
    required this.id,
    required this.title,
    required this.topic,
    required this.messageCount,
    required this.lastMessageAtUtc,
  });

  final String id;
  final String title;
  final String topic;
  final int messageCount;
  final String lastMessageAtUtc;

  factory TutorConversationListItem.fromJson(Map<String, dynamic> json) {
    return TutorConversationListItem(
      id: json['id'] as String,
      title: json['title'] as String? ?? '',
      topic: json['topic'] as String? ?? 'General',
      messageCount: (json['messageCount'] as num?)?.toInt() ?? 0,
      lastMessageAtUtc: json['lastMessageAtUtc'] as String? ?? '',
    );
  }
}

class TutorMessage {
  const TutorMessage({
    required this.id,
    required this.role,
    required this.content,
    required this.modelUsed,
    required this.sentAtUtc,
  });

  final String id;
  final String role;
  final String content;
  final String modelUsed;
  final String sentAtUtc;

  factory TutorMessage.fromJson(Map<String, dynamic> json) {
    return TutorMessage(
      id: json['id'] as String,
      role: json['role'] as String? ?? 'assistant',
      content: json['content'] as String? ?? '',
      modelUsed: json['modelUsed'] as String? ?? '',
      sentAtUtc: json['sentAtUtc'] as String? ?? '',
    );
  }
}

class TutorConversationDetail {
  const TutorConversationDetail({
    required this.id,
    required this.title,
    required this.topic,
    required this.lastMessageAtUtc,
    required this.messages,
  });

  final String id;
  final String title;
  final String topic;
  final String lastMessageAtUtc;
  final List<TutorMessage> messages;

  factory TutorConversationDetail.fromJson(Map<String, dynamic> json) {
    return TutorConversationDetail(
      id: json['id'] as String,
      title: json['title'] as String? ?? '',
      topic: json['topic'] as String? ?? 'General',
      lastMessageAtUtc: json['lastMessageAtUtc'] as String? ?? '',
      messages: (json['messages'] as List<dynamic>? ?? const [])
          .map((e) => TutorMessage.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}

class SendTutorMessageResult {
  const SendTutorMessageResult({
    required this.conversationId,
    required this.userMessage,
    required this.assistantMessage,
  });

  final String conversationId;
  final TutorMessage userMessage;
  final TutorMessage assistantMessage;

  factory SendTutorMessageResult.fromJson(Map<String, dynamic> json) {
    return SendTutorMessageResult(
      conversationId: json['conversationId'] as String,
      userMessage: TutorMessage.fromJson(json['userMessage'] as Map<String, dynamic>),
      assistantMessage: TutorMessage.fromJson(json['assistantMessage'] as Map<String, dynamic>),
    );
  }
}
